using Skyblivion.OBSLexicalParser.TES5.Types;

namespace Skyblivion.OBSLexicalParser.TES5.Factory
{
    static class TES5TypeFactory
    {
        public const string
            TES4Prefix = "TES4",
            TES4_Prefix = "TES4_",
            SKYBPrefix = "SKYB";

        private static ITES5Type? MemberByValue(string typeName)
        {
            if (typeName == TES5VoidType.OriginalNameConst) { return TES5VoidType.Instance; }
            TES5BasicType? basicTypeFromName = TES5BasicType.GetFirstOrNullCaseInsensitive(typeName);
            return basicTypeFromName;
        }
        public static ITES5Type MemberByValue(string typeName, TES5BasicType basicType, bool allowNativeTypeInference = true)
        {
            ITES5Type? typeByName = MemberByValue(typeName);
            if (typeByName != null) { return typeByName; }
            return new TES5CustomType(typeName, TES4Prefix, basicType, allowNativeTypeInference);
        }
    }
}