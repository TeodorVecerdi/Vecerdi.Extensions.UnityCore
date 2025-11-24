using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

[TestClass]
public class MotionHandleAwaitSuppressorTests {
    // Define a MotionHandle class for our tests
    private const string MotionHandleDefinition =
        """
        /// <summary>Docs</summary>
        public class MotionHandle {
            /// <summary>Docs</summary>
            public bool IsCompleted { get; }
            /// <summary>Docs</summary>
            public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => System.Threading.Tasks.Task.CompletedTask.GetAwaiter();
        }
        """;

    [TestMethod]
    public async Task CS4014_MotionHandleInvocation_IsSuppressed() {
        // Define test code with CS4014 warning on MotionHandle
        const string source = $$"""

                                using System.Threading.Tasks;

                                class TestClass
                                {
                                    async Task Method()
                                    {
                                        // This would normally trigger CS4014, but we want to suppress it
                                        CreateMotionHandle();
                                        await Task.Delay(1);
                                    }

                                    MotionHandle CreateMotionHandle()
                                    {
                                        return new MotionHandle();
                                    }
                                }

                                {{MotionHandleDefinition}}
                                """;

        var test = new CSharpAnalyzerTest<MotionHandleAwaitSuppressor, DefaultVerifier> {
            TestCode = source,
            CompilerDiagnostics = CompilerDiagnostics.Warnings,
            ExpectedDiagnostics = { DiagnosticResult.CompilerWarning("CS4014").WithSpan(9, 9, 9, 29).WithIsSuppressed(true) },
        };

        await test.RunAsync();
    }

    [TestMethod]
    public async Task CS4014_TaskInvocation_IsNotSuppressed() {
        // Define test code with CS4014 warning on Task (which should not be suppressed)
        const string source = $$"""
                                using System.Threading.Tasks;

                                class TestClass
                                {
                                    async Task Method()
                                    {
                                        // This should still trigger CS4014 because it's not a MotionHandle
                                        CreateTask();
                                        await Task.Delay(1);
                                    }

                                    Task CreateTask()
                                    {
                                        return Task.CompletedTask;
                                    }
                                }

                                {{MotionHandleDefinition}}
                                """;

        var test = new CSharpAnalyzerTest<MotionHandleAwaitSuppressor, DefaultVerifier> {
            TestCode = source,
            CompilerDiagnostics = CompilerDiagnostics.Warnings,
            ExpectedDiagnostics = { DiagnosticResult.CompilerWarning("CS4014").WithSpan(8, 9, 8, 21).WithIsSuppressed(false) },
        };

        await test.RunAsync();
    }

    [TestMethod]
    public async Task CS4014_MotionHandleAwaitedInvocation_NoWarning() {
        // Define test code where MotionHandle is properly awaited (no warning should occur)
        const string source = $$"""
                                using System.Threading.Tasks;

                                class TestClass
                                {
                                    async Task Method()
                                    {
                                        // This should not trigger CS4014 because it's awaited
                                        await CreateMotionHandle();
                                    }

                                    MotionHandle CreateMotionHandle()
                                    {
                                        return new MotionHandle();
                                    }
                                }

                                {{MotionHandleDefinition}}
                                """;

        var test = new CSharpAnalyzerTest<MotionHandleAwaitSuppressor, DefaultVerifier> {
            TestCode = source,
            CompilerDiagnostics = CompilerDiagnostics.Warnings,
        };

        await test.RunAsync();
    }

    [TestMethod]
    public async Task CS4014_MotionHandleWithDiscardOperator_IsSuppressed() {
        // Define test code with MotionHandle using discard operator
        const string source = $$"""
                                using System.Threading.Tasks;

                                class TestClass
                                {
                                    async Task Method()
                                    {
                                        // This should not trigger CS4014 because it's awaited
                                        _ = CreateMotionHandle();
                                        await Task.Delay(1);
                                    }

                                    MotionHandle CreateMotionHandle()
                                    {
                                        return new MotionHandle();
                                    }
                                }

                                {{MotionHandleDefinition}}
                                """;

        var test = new CSharpAnalyzerTest<MotionHandleAwaitSuppressor, DefaultVerifier> {
            TestCode = source,
            CompilerDiagnostics = CompilerDiagnostics.Warnings,
        };

        await test.RunAsync();
    }
}
