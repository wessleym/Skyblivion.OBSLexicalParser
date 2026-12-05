using Skyblivion.OBSLexicalParser.TES4.AST.Code;

namespace Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall
{
    internal interface ITES4Function
    {
        public string SimpleOutput { get; }
        public TES4Comment? Comment { get; }
    }
}
