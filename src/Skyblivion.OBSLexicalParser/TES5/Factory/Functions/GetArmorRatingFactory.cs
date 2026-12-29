using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class GetArmorRatingFactory : IFunctionFactory//WTM:  Change:  Added (SKSE)
    {
        private readonly GetWornFormFactory getWornFormFactory;
        public GetArmorRatingFactory(TES5ObjectCallFactory objectCallFactory)
        {
            getWornFormFactory = new GetWornFormFactory("GetArmorRating", objectCallFactory);
        }

        public ITES5CodeChunk ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            return getWornFormFactory.CreateAccumulatedValue(calledOn, function, globalScope);
        }
    }
}
