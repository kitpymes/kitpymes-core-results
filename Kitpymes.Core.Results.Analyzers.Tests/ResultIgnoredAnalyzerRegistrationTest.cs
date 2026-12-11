using Kitpymes.Core.Results.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;

namespace Kitpymes.Core.Results.Analyzers.Tests
{
    // Lo que el analizador declara y registra, mirado sin compilar nada: los textos del diagnóstico que ve
    // el usuario, la ejecución en paralelo y que sin Result en la compilación no se registra nada.
    [TestClass]
    public class ResultIgnoredAnalyzerRegistrationTest
    {
        [TestMethod]
        public void SupportedDiagnostics_Passing_Analyzer_Returns_TextsShownToTheUser()
        {
            var rule = new ResultIgnoredAnalyzer().SupportedDiagnostics[0];

            Assert.AreEqual("No ignores el Result", rule.Title.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual("Usage", rule.Category);
            Assert.AreEqual("Un Result lleva los errores de negocio. Tirarlo sin mirarlo esconde el fallo.", rule.Description.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.AreEqual("https://github.com/kitpymes/kitpymes-core-results#kpy0003", rule.HelpLinkUri);
            Assert.AreEqual(DiagnosticSeverity.Error, rule.DefaultSeverity);
        }

        [TestMethod]
        public void Initialize_Passing_Context_Returns_ConcurrentAndWithoutGeneratedCode()
        {
            var context = new RecordingAnalysisContext();

            new ResultIgnoredAnalyzer().Initialize(context);

            Assert.IsTrue(context.Concurrent, "El analizador tiene que pedir ejecución en paralelo.");
            Assert.AreEqual(GeneratedCodeAnalysisFlags.None, context.GeneratedCode);
            Assert.AreEqual(1, context.CompilationStartActions.Count);
        }

        [TestMethod]
        public void Initialize_Passing_CompilationWithoutResults_Returns_NoOperationAction()
        {
            var actual = OperationActionsFor(withResults: false);

            Assert.AreEqual(0, actual, "Sin Kitpymes.Core.Results en la compilación no hay nada que analizar.");
        }

        [TestMethod]
        public void Initialize_Passing_CompilationWithResults_Returns_OneOperationActionForStatements()
        {
            var actual = OperationActionsFor(withResults: true);

            Assert.AreEqual(1, actual);
        }

        private static int OperationActionsFor(bool withResults)
        {
            var references = new List<MetadataReference> { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };

            if (withResults)
            {
                references.Add(MetadataReference.CreateFromFile(typeof(Result).Assembly.Location));
            }

            var compilation = CSharpCompilation.Create("Prueba", Array.Empty<SyntaxTree>(), references);
            var context = new RecordingAnalysisContext();
            new ResultIgnoredAnalyzer().Initialize(context);

            var start = new RecordingCompilationStartContext(compilation);
            context.CompilationStartActions[0](start);

            return start.OperationActions;
        }

        private sealed class RecordingAnalysisContext : AnalysisContext
        {
            public bool Concurrent { get; private set; }

            public GeneratedCodeAnalysisFlags? GeneratedCode { get; private set; }

            public List<Action<CompilationStartAnalysisContext>> CompilationStartActions { get; } = new ();

            public override void EnableConcurrentExecution() => Concurrent = true;

            public override void ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags analysisMode) => GeneratedCode = analysisMode;

            public override void RegisterCompilationStartAction(Action<CompilationStartAnalysisContext> action) => CompilationStartActions.Add(action);

            public override void RegisterCompilationAction(Action<CompilationAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterCompilationAction.");

            public override void RegisterSemanticModelAction(Action<SemanticModelAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterSemanticModelAction.");

            public override void RegisterSymbolAction(Action<SymbolAnalysisContext> action, ImmutableArray<SymbolKind> symbolKinds) => throw new AssertFailedException("No se esperaba RegisterSymbolAction.");

            public override void RegisterCodeBlockStartAction<TLanguageKindEnum>(Action<CodeBlockStartAnalysisContext<TLanguageKindEnum>> action) => throw new AssertFailedException("No se esperaba RegisterCodeBlockStartAction.");

            public override void RegisterCodeBlockAction(Action<CodeBlockAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterCodeBlockAction.");

            public override void RegisterSyntaxTreeAction(Action<SyntaxTreeAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterSyntaxTreeAction.");

            public override void RegisterSyntaxNodeAction<TLanguageKindEnum>(Action<SyntaxNodeAnalysisContext> action, ImmutableArray<TLanguageKindEnum> syntaxKinds) => throw new AssertFailedException("No se esperaba RegisterSyntaxNodeAction.");
        }

        private sealed class RecordingCompilationStartContext : CompilationStartAnalysisContext
        {
            public RecordingCompilationStartContext(Compilation compilation)
                : base(compilation, new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty), CancellationToken.None)
            {
            }

            public int OperationActions { get; private set; }

            public override void RegisterOperationAction(Action<OperationAnalysisContext> action, ImmutableArray<OperationKind> operationKinds)
            {
                CollectionAssert.AreEqual(new[] { OperationKind.ExpressionStatement }, operationKinds.ToArray());
                OperationActions++;
            }

            public override void RegisterCompilationEndAction(Action<CompilationAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterCompilationEndAction.");

            public override void RegisterSemanticModelAction(Action<SemanticModelAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterSemanticModelAction.");

            public override void RegisterSymbolAction(Action<SymbolAnalysisContext> action, ImmutableArray<SymbolKind> symbolKinds) => throw new AssertFailedException("No se esperaba RegisterSymbolAction.");

            public override void RegisterCodeBlockStartAction<TLanguageKindEnum>(Action<CodeBlockStartAnalysisContext<TLanguageKindEnum>> action) => throw new AssertFailedException("No se esperaba RegisterCodeBlockStartAction.");

            public override void RegisterCodeBlockAction(Action<CodeBlockAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterCodeBlockAction.");

            public override void RegisterSyntaxTreeAction(Action<SyntaxTreeAnalysisContext> action) => throw new AssertFailedException("No se esperaba RegisterSyntaxTreeAction.");

            public override void RegisterSyntaxNodeAction<TLanguageKindEnum>(Action<SyntaxNodeAnalysisContext> action, ImmutableArray<TLanguageKindEnum> syntaxKinds) => throw new AssertFailedException("No se esperaba RegisterSyntaxNodeAction.");
        }
    }
}
