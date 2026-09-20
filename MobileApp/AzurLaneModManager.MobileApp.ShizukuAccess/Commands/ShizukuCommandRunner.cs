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
    public async Task<ShizukuCommandResult> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken, TimeSpan? timeout = null)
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
            using CancellationTokenRegistration registration = linkedSource.Token.Register(() => DestroyQuietly(process));

            using ParcelFileDescriptor? standardInput = process.OutputStream;
            using StreamReader standardOutputReader = new(OpenDetached(process.InputStream));
            using StreamReader standardErrorReader = new(OpenDetached(process.ErrorStream));

            Task<string> standardOutputTask = standardOutputReader.ReadToEndAsync();
            Task<string> standardErrorTask = standardErrorReader.ReadToEndAsync();
            int exitCode = await Task.Run(process.WaitFor, CancellationToken.None);
            string standardOutput = await standardOutputTask;
            string standardError = await standardErrorTask;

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
    }

    /// <summary>
    /// Starts a command and returns a stream over its output. Disposing the stream stops the command.
    /// </summary>
    public Stream StartStreaming(IReadOnlyList<string> arguments, string filePath)
    {
        IRemoteProcess process = StartProcess(arguments);
        try
        {
            using ParcelFileDescriptor? standardInput = process.OutputStream;
            return new ShizukuProcessStream(process, filePath, OpenDetached(process.InputStream), OpenDetached(process.ErrorStream));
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

    private static IRemoteProcess StartProcess(IReadOnlyList<string> arguments)
    {
        IBinder? binder = RikkaShizuku.Binder;
        IShizukuService? service = binder is null ? null : IShizukuService.Stub.AsInterface(binder);
        if (service is null)
            throw new AzurLaneFileAccessUnavailableException("The Shizuku service is not connected");

        IRemoteProcess? process = service.NewProcess(arguments.ToArray(), null, null);
        return process ?? throw new AzurLaneFileAccessUnavailableException("Shizuku did not start the process");
    }

    private static FileStream OpenDetached(ParcelFileDescriptor? descriptor)
    {
        if (descriptor is null)
            throw new AzurLaneFileOperationFailedException("command", "Shizuku returned no pipe for the process");

        // The stream takes over the raw file descriptor so reads go straight to the pipe.
        using (descriptor)
        {
            int fileDescriptor = descriptor.DetachFd();
            return new FileStream(new SafeFileHandle(fileDescriptor, ownsHandle: true), FileAccess.Read, bufferSize: 4096);
        }
    }
}
