using System.Diagnostics;
using Android.OS;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using Microsoft.Win32.SafeHandles;
using Moe.Shizuku.Server;
using RikkaShizuku = Rikka.Shizuku.Shizuku;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Commands;

/// <summary>
/// Runs commands through Shizuku's privileged process. Commands are passed as separate arguments and never
/// through a shell, so file names cannot be misread as shell syntax.
/// </summary>
internal sealed class ShizukuCommandRunner
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Runs a command to completion and returns its exit code and output.
    /// </summary>
    public Task<ShizukuCommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken, TimeSpan? timeout = null)
    {
        return RunCoreAsync(arguments, null, cancellationToken, timeout);
    }

    /// <summary>
    /// Runs a command to completion with the input stream as its standard input, and returns its exit code and output.
    /// The command sees the end of its input once the stream has been read completely.
    /// </summary>
    public Task<ShizukuCommandResult> RunWithInputAsync(IReadOnlyList<string> arguments, Stream input, CancellationToken cancellationToken, TimeSpan? timeout = null)
    {
        return RunCoreAsync(arguments, input, cancellationToken, timeout);
    }

    /// <summary>
    /// Starts a command and returns a stream over its output. Disposing the stream stops the command.
    /// </summary>
    /// <param name="translateException">
    /// Turns an exception from reading the stream (after this method has already returned) into the matching
    /// file access exception, the same way a failure during <see cref="RunAsync"/> or <see cref="RunWithInputAsync"/>
    /// would be translated.
    /// </param>
    public Stream StartStreaming(IReadOnlyList<string> arguments, string filePath, Func<Exception, Exception> translateException)
    {
        IRemoteProcess process = StartProcess(arguments);
        try
        {
            using ParcelFileDescriptor? standardInput = process.OutputStream;
            return new ShizukuProcessStream(process, filePath, OpenDetached(process.InputStream, FileAccess.Read), OpenDetached(process.ErrorStream, FileAccess.Read), translateException);
        }
        catch
        {
            DestroyQuietly(process);
            process.Dispose();
            throw;
        }
    }

    internal static void DestroyQuietly(IRemoteProcess process)
    {
        try
        {
            process.Destroy();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuCommandRunner)}] Destroying the process failed: {exception.Message}");
        }
    }

    private static async Task<ShizukuCommandResult> RunCoreAsync(IReadOnlyList<string> arguments, Stream? input, CancellationToken cancellationToken, TimeSpan? timeout)
    {
        string commandName = arguments[0];
        TimeSpan effectiveTimeout = timeout ?? DefaultTimeout;
        using CancellationTokenSource timeoutSource = new(effectiveTimeout);
        using CancellationTokenSource linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        Stopwatch stopwatch = Stopwatch.StartNew();

        IRemoteProcess process = StartProcess(arguments);
        try
        {
            // Cancelling or timing out destroys the process, which ends its output and lets the reads finish.
            using CancellationTokenRegistration registration = linkedSource.Token.Register(DestroyProcessOnCancellation);

            using StreamReader standardOutputReader = new(OpenDetached(process.InputStream, FileAccess.Read));
            using StreamReader standardErrorReader = new(OpenDetached(process.ErrorStream, FileAccess.Read));

            Task inputTask = WriteStandardInputAsync(process.OutputStream, input, linkedSource.Token);
            Task<string> standardOutputTask = standardOutputReader.ReadToEndAsync();
            Task<string> standardErrorTask = standardErrorReader.ReadToEndAsync();
            int exitCode = await Task.Run(process.WaitFor, CancellationToken.None);
            string standardOutput = await standardOutputTask;
            string standardError = await standardErrorTask;

            try
            {
                await inputTask;
            }
            catch (IOException) when (exitCode != 0)
            {
                // A command that failed stops reading its input; its exit code and error output report the failure.
            }
            catch (System.OperationCanceledException) when (linkedSource.IsCancellationRequested)
            {
                // Handled by the timeout and cancellation checks below.
            }

            if (timeoutSource.IsCancellationRequested)
                throw new AzurLaneFileOperationFailedException("command", $"{commandName} timed out after {effectiveTimeout.TotalSeconds:0} seconds");

            cancellationToken.ThrowIfCancellationRequested();

            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuCommandRunner)}] {commandName} exited with {exitCode} in {stopwatch.ElapsedMilliseconds} ms");
            return new ShizukuCommandResult(exitCode, standardOutput, standardError);
        }
        finally
        {
            DestroyQuietly(process);
            process.Dispose();
        }

        void DestroyProcessOnCancellation() => DestroyQuietly(process);
    }

    private static async Task WriteStandardInputAsync(ParcelFileDescriptor? descriptor, Stream? input, CancellationToken cancellationToken)
    {
        if (input is null)
        {
            descriptor?.Dispose();
            return;
        }

        // Disposing the stream closes the pipe, which is what tells the command that its input has ended.
        await using FileStream standardInput = OpenDetached(descriptor, FileAccess.Write);
        await input.CopyToAsync(standardInput, cancellationToken);
    }

    private static IRemoteProcess StartProcess(IReadOnlyList<string> arguments)
    {
        IBinder? binder = RikkaShizuku.Binder;
        IShizukuService? service = binder is null ? null : IShizukuService.Stub.AsInterface(binder);
        if (service is null)
            throw new AzurLaneFileAccessUnavailableException("The Shizuku service is not connected");

        IRemoteProcess? process = service.NewProcess(arguments.ToArray(), null, null);
        return process ?? throw new AzurLaneFileAccessUnavailableException("Shizuku did not start the process");
    }

    private static FileStream OpenDetached(ParcelFileDescriptor? descriptor, FileAccess access)
    {
        if (descriptor is null)
            throw new AzurLaneFileOperationFailedException("command", "Shizuku returned no pipe for the process");

        // The stream takes over the raw file descriptor so reads go straight to the pipe.
        using (descriptor)
        {
            int fileDescriptor = descriptor.DetachFd();
            return new FileStream(new SafeFileHandle(fileDescriptor, ownsHandle: true), access, bufferSize: 4096);
        }
    }
}
