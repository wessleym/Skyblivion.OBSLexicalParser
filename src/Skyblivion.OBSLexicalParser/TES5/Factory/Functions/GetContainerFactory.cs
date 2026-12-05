using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.Context;
using Skyblivion.OBSLexicalParser.TES5.Types;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class GetContainerFactory : GetContainerOrGetActionRefFactory
    {
        public GetContainerFactory()
            : base(TES5LocalVariableParameterMeaning.CONTAINER, LastContainerProperty)
        { }

        public static readonly TES5Property LastContainerProperty = new TES5Property("LastContainer", TES5BasicType.T_OBJECTREFERENCE, null, null, null, variable: true);
    }
}