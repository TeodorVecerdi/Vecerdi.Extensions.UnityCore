using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.UnityCore.Tests.Logging;

[TestFixture]
public sealed class LoggerHubTests {
    [Test]
    public void EntriesWrittenBeforeAnyTarget_AreReplayedInOrder_WhenAFactoryArrives() {
        var hub = new LoggerHub();
        var failure = new InvalidOperationException("boom");
        hub.For("A").LogInformation("first {Number}", 1);
        hub.For("B").LogError(failure, "second");

        var factory = new RecordingFactory();
        hub.Initialize(factory);

        Assert.That(factory.Lines, Is.EqualTo(new[] { "A|Information|first 1", "B|Error|second" }));
        Assert.That(factory.Entries[1].Exception, Is.SameAs(failure));
    }

    [Test]
    public void EntriesWrittenBeforeAnyTarget_AreReplayed_WhenAFallbackArrives() {
        var hub = new LoggerHub();
        hub.For("A").LogWarning("early");

        var fallback = new RecordingFactory();
        hub.SetFallback(() => fallback);

        Assert.That(fallback.Lines, Is.EqualTo(new[] { "A|Warning|early" }));
    }

    [Test]
    public void Replay_HappensOnce() {
        var hub = new LoggerHub();
        hub.For("A").LogInformation("early");

        var first = new RecordingFactory();
        var second = new RecordingFactory();
        hub.Initialize(first);
        hub.Initialize(second);

        Assert.That(first.Lines, Has.Length.EqualTo(1));
        Assert.That(second.Lines, Is.Empty);
    }

    [Test]
    public void EntriesBelowInformation_AreNotKept() {
        var hub = new LoggerHub();
        var logger = hub.For("A");
        logger.LogDebug("noise");
        logger.LogTrace("more noise");

        Assert.That(logger.IsEnabled(LogLevel.Debug), Is.False);
        Assert.That(logger.IsEnabled(LogLevel.Information), Is.True);

        var factory = new RecordingFactory();
        hub.Initialize(factory);
        Assert.That(factory.Lines, Is.Empty);
    }

    [Test]
    public void BeyondTheCapacity_TheFirstEntriesAreKept_AndTheRestCounted() {
        var hub = new LoggerHub();
        var logger = hub.For("A");
        for (var i = 0; i < LoggerHub.BufferCapacity + 5; i++) {
            logger.LogInformation("entry {Index}", i);
        }

        var factory = new RecordingFactory();
        hub.Initialize(factory);

        Assert.That(factory.Entries.Count, Is.EqualTo(LoggerHub.BufferCapacity + 1));
        Assert.That(factory.Lines[0], Is.EqualTo("A|Information|entry 0"));
        Assert.That(factory.Lines[LoggerHub.BufferCapacity - 1], Is.EqualTo($"A|Information|entry {LoggerHub.BufferCapacity - 1}"));

        var notice = factory.Entries[^1];
        Assert.That(notice.Category, Is.EqualTo(LoggerHub.OwnCategory));
        Assert.That(notice.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(notice.Message, Does.StartWith("5 log entries"));
    }

    [Test]
    public void ALoggerObtainedEarly_FollowsEveryLaterTarget() {
        var hub = new LoggerHub();
        var logger = hub.For("Static");
        var fallback = new RecordingFactory();
        var host = new RecordingFactory();

        hub.SetFallback(() => fallback);
        logger.LogInformation("to the fallback");

        hub.Initialize(host);
        logger.LogInformation("to the host");

        hub.Initialize(null);
        logger.LogInformation("to the fallback again");

        Assert.That(fallback.Lines, Is.EqualTo(new[] { "Static|Information|to the fallback", "Static|Information|to the fallback again" }));
        Assert.That(host.Lines, Is.EqualTo(new[] { "Static|Information|to the host" }));
    }

    [Test]
    public void TheFallback_IsBuiltOnlyWhenNeeded_AndOnce() {
        var hub = new LoggerHub();
        var built = 0;
        var fallback = new RecordingFactory();
        Func<ILoggerFactory> provider = () => {
            built++;
            return fallback;
        };

        hub.SetFallback(provider);
        Assert.That(built, Is.EqualTo(0), "nothing was waiting and nothing has logged");

        hub.For("A").LogInformation("one");
        hub.For("B").LogInformation("two");
        hub.SetFallback(provider);
        hub.For("A").LogInformation("three");

        Assert.That(built, Is.EqualTo(1));
        Assert.That(fallback.Lines, Has.Length.EqualTo(3));
    }

    [Test]
    public void ADisposedFactory_IsDropped_InFavourOfTheFallback() {
        var hub = new LoggerHub();
        var fallback = new RecordingFactory();
        var host = new RecordingFactory();
        hub.SetFallback(() => fallback);
        hub.Initialize(host);
        var logger = hub.For("A");
        logger.LogInformation("to the host");

        host.Dispose();
        Assert.DoesNotThrow(() => hub.For("Fresh").LogInformation("after dispose"));
        logger.LogInformation("also after dispose");

        Assert.That(fallback.Lines, Is.EqualTo(new[] { "Fresh|Information|after dispose", "A|Information|also after dispose" }));
    }

    [Test]
    public void WithTheTargetsGoneAgain_EntriesWait_ForTheNextOne() {
        var hub = new LoggerHub();
        var logger = hub.For("A");
        var first = new RecordingFactory();
        hub.Initialize(first);
        hub.Initialize(null);

        logger.LogInformation("between hosts");
        Assert.That(first.Lines, Is.Empty);

        var second = new RecordingFactory();
        hub.Initialize(second);
        Assert.That(second.Lines, Is.EqualTo(new[] { "A|Information|between hosts" }));
    }

    [Test]
    public void CategoryName_FollowsLoggerOfT() {
        Assert.That(Loggers.CategoryName(typeof(LoggerHubTests)), Is.EqualTo("Vecerdi.Extensions.UnityCore.Tests.Logging.LoggerHubTests"));
        Assert.That(Loggers.CategoryName(typeof(Dictionary<,>)), Is.EqualTo("System.Collections.Generic.Dictionary"));
        Assert.That(Loggers.CategoryName(typeof(RecordingFactory)), Is.EqualTo("Vecerdi.Extensions.UnityCore.Tests.Logging.LoggerHubTests.RecordingFactory"));
    }

    [Test]
    public void CategoryName_OfATypeNestedInAGenericType_KeepsTheNestedName() {
        const string expected = "Vecerdi.Extensions.UnityCore.Tests.Logging.LoggerHubTests.Outer.Inner";

        Assert.That(Loggers.CategoryName(typeof(Outer<>.Inner)), Is.EqualTo(expected));
        Assert.That(Loggers.CategoryName(typeof(Outer<int>.Inner)), Is.EqualTo(expected));
        Assert.That(Loggers.CategoryName(typeof(Dictionary<string, int>)), Is.EqualTo("System.Collections.Generic.Dictionary"));
    }

    [Test]
    public void For_WithAType_NamesTheCategoryAsForOfTDoes() {
        Assert.That(Loggers.CategoryName(typeof(StaticHelper)), Is.EqualTo("Vecerdi.Extensions.UnityCore.Tests.Logging.LoggerHubTests.StaticHelper"));
        Assert.That(Loggers.For(typeof(StaticHelper)), Is.SameAs(Loggers.For("Vecerdi.Extensions.UnityCore.Tests.Logging.LoggerHubTests.StaticHelper")));
        Assert.Throws<ArgumentNullException>(() => Loggers.For((Type)null!));
    }

    private static class StaticHelper { }

    private sealed class Outer<T> {
        public sealed class Inner { }
    }

    private sealed class RecordingFactory : ILoggerFactory {
        private bool m_Disposed;

        public List<(string Category, LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];
        public string[] Lines => Entries.Select(static e => $"{e.Category}|{e.Level}|{e.Message}").ToArray();

        public ILogger CreateLogger(string categoryName) => m_Disposed ? throw new ObjectDisposedException(nameof(RecordingFactory)) : new RecordingLogger(this, categoryName);
        public void AddProvider(ILoggerProvider provider) { }
        public void Dispose() => m_Disposed = true;

        private sealed class RecordingLogger(RecordingFactory factory, string categoryName) : ILogger {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
                factory.Entries.Add((categoryName, logLevel, formatter(state, exception), exception));
            }
        }
    }
}
