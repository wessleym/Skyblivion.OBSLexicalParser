using Skyblivion.OBSLexicalParser.TES4.AST.Code;

namespace Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall
{
    internal class TES4FakeFunction : ITES4Function
    {
        public TES4FakeFunction(string output, TES4Comment? comment)
        {
            SimpleOutput = output;
            Comment = comment;
        }

        public string SimpleOutput { get; }

        public TES4Comment? Comment { get; }
    }
}
