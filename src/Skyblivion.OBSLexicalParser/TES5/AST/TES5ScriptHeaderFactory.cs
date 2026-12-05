using Skyblivion.OBSLexicalParser.TES5.Factory;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Collections.Generic;

namespace Skyblivion.OBSLexicalParser.TES5.AST
{
    class TES5ScriptHeaderFactory
    {
        private readonly Dictionary<string, TES5ScriptHeader> cache = new Dictionary<string, TES5ScriptHeader>(StringComparer.OrdinalIgnoreCase);
        public TES5ScriptHeaderFactory() { }

        public TES5ScriptHeader? TryGetScriptHeader(string scriptName)
        {
            TES5ScriptHeader? header;
            return cache.TryGetValue(scriptName, out header) ? header : null;
        }

        private static TES5ScriptHeader Construct(string scriptName, ITES5Type type, string scriptNamePrefix, bool isHidden)
        {
            return new TES5ScriptHeader(scriptName, type, scriptNamePrefix, isHidden);
        }

        public TES5ScriptHeader GetFromCacheOrConstructByBasicType(string scriptName, ITES5Type type, string scriptNamePrefix, bool isHidden, bool allowNativeTypeInference = false)
        {
            TES5ScriptHeader? header = TryGetScriptHeader(scriptName);
            if (header != null) { return header; }
            TES5BasicType? basicType = type as TES5BasicType;
            if (basicType != null) { type = TES5TypeFactory.MemberByValue(scriptName, basicType, allowNativeTypeInference: allowNativeTypeInference); }
            header = Construct(scriptName, type, scriptNamePrefix, isHidden);
            cache.Add(scriptName, header);
            return header;
        }
    }
}
