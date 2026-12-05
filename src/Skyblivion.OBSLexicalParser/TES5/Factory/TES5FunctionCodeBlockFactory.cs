using Skyblivion.OBSLexicalParser.TES5.AST.Block;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System.Collections.Generic;

namespace Skyblivion.OBSLexicalParser.TES5.Factory
{
    internal static class TES5FunctionCodeBlockFactory
    {
        public static TES5FunctionCodeBlock Create(string name, ITES5Type returnType, IEnumerable<TES5SignatureParameter> parameters)
        {
            TES5FunctionScope functionScope = new TES5FunctionScope(name);
            TES5FunctionCodeBlock functionCodeBlock = new TES5FunctionCodeBlock(functionScope, TES5CodeScopeFactory.CreateCodeScopeRoot(functionScope), returnType, false, false);
            foreach (var parameter in parameters)
            {
                functionCodeBlock.FunctionScope.AddParameter(parameter);
            }
            return functionCodeBlock;
        }
    }
}
