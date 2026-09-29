using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Tests.Mvvm;

public sealed class ExceptionMessagesTests
{
    [Fact]
    public void DescribesARegisteredExceptionAndFallsBackForEverythingElse()
    {
        ExceptionMessages messages = new ExceptionMessages("Something went wrong.");
        ExceptionMessages afterFirstAdd = messages.Add<FirstException>("Fixed text.");
        ExceptionMessages afterSecondAdd = messages.Add<SecondException>(exception => $"Detail: {exception.Detail}");

        Assert.Same(messages, afterFirstAdd);
        Assert.Same(messages, afterSecondAdd);
        Assert.Equal("Fixed text.", messages.Describe(new FirstException()));
        Assert.Equal("Detail: abc", messages.Describe(new SecondException("abc")));
        Assert.Equal("Something went wrong.", messages.Describe(new InvalidOperationException()));
        Assert.Equal("Something went wrong.", messages.Describe(new SecondExceptionSubclass("abc")));
    }

    private sealed class FirstException : Exception
    {
    }

    private class SecondException : Exception
    {
        public SecondException(string detail)
        {
            Detail = detail;
        }

        public string Detail { get; }
    }

    private sealed class SecondExceptionSubclass : SecondException
    {
        public SecondExceptionSubclass(string detail)
            : base(detail)
        {
        }
    }
}
