using Skyblivion.OBSLexicalParser.Builds;
using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class PlayGroupFactory : IFunctionFactory
    {
        private readonly TES5ObjectCallFactory objectCallFactory;
        public PlayGroupFactory(TES5ObjectCallFactory objectCallFactory)
        {
            this.objectCallFactory = objectCallFactory;
        }

        public ITES5CodeChunk ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            TES4FunctionArguments functionArguments = function.Arguments;
            TES5ObjectCallArguments convertedArguments = new TES5ObjectCallArguments() { new TES5String(functionArguments[0].StringValue), new TES5Bool((int)functionArguments[1].Constant != 0) };
            return this.objectCallFactory.CreateObjectCall(calledOn, "PlayGamebryoAnimation", convertedArguments, comment: function.Comment);
        }
    }
}