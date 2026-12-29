using Skyblivion.OBSLexicalParser.Builds;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace Skyblivion.OBSLexicalParser.TES5.AST.Object
{
    class TES5PlayerReference : ITES5Referencer
    {
        public TES5PlayerReference() { }

        public const string PlayerRefName = "PlayerRef";

        public string OutputSingle => PlayerRefName;

        public IEnumerable<string> Output => [OutputSingle];

        public string Name => PlayerRefName;

        public ITES5VariableOrProperty? ReferencesTo => null;

        public ITES5Type TES5Type => TES5TypeStatic;

        public static readonly TES5BasicType TES5TypeStatic = TES5BasicType.T_ACTOR;

        public const int FormID = 0x14;

        public static bool EqualsPlayer(string name)
        {
            return name.Equals("player", StringComparison.OrdinalIgnoreCase) || name.Equals(PlayerRefName, StringComparison.OrdinalIgnoreCase);
        }
        public static bool EqualsPlayer(ITES5Referencer referencer)
        {
            return EqualsPlayer(referencer.Name);
        }
    }
}