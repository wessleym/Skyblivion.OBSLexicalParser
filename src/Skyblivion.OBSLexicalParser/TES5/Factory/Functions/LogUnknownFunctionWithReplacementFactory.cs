using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    internal class LogUnknownFunctionWithReplacementFactory : IFunctionFactory
    {
        private readonly LogUnknownFunctionFactory logUnknownFunctionFactory;
        private readonly ITES5Value replacement;
        public LogUnknownFunctionWithReplacementFactory(LogUnknownFunctionFactory logUnknownFunctionFactory, ITES5Value replacement)
        {
            this.logUnknownFunctionFactory = logUnknownFunctionFactory;
            this.replacement = replacement;
        }

        public ITES5Value CreateLogCallAndGetReplacement(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope)
        {
            codeScope.AddChunk(logUnknownFunctionFactory.CreateLogCall(calledOn, function, replacement, globalScope));
            return replacement;
        }

        ITES5CodeChunk IFunctionFactory.ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            return CreateLogCallAndGetReplacement(calledOn, function, codeScope, globalScope);
        }
    }
}
