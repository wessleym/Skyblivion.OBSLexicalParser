using Skyblivion.ESReader.Extensions;
using Skyblivion.OBSLexicalParser.Builds;
using Skyblivion.OBSLexicalParser.TES4.AST.Code;
using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Block;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Code.Branch;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Types;

namespace Skyblivion.OBSLexicalParser.TES5.Factory
{
    internal class GetWornFormFactory
    {
        private readonly string innerFunctionName, outerFunctionName;
        private readonly TES5ObjectCallFactory objectCallFactory;
        public GetWornFormFactory(string functionName, TES5ObjectCallFactory objectCallFactory)
        {
            innerFunctionName = functionName;
            this.objectCallFactory = objectCallFactory;
            outerFunctionName = functionName + "OfWornForm";
        }

        public ITES5Value CreateAccumulatedValue(ITES5Referencer calledOn, TES4Function function, TES5GlobalScope globalScope)
        {
            globalScope.AddFunction(GetGetValueOfWornFormFunctionCodeBlock(calledOn, function.Comment));
            ITES5Value? accumulatedStatement = null;
            for (int slotMask = 0x00000004; slotMask <= 0x00000200; slotMask *= 2)//From body to shield
            {
                TES5ObjectCallCustom objectCall = GetGetValueOfWornFormObjectCall(globalScope, slotMask);
                if (accumulatedStatement == null)
                {
                    accumulatedStatement = objectCall;
                }
                else
                {
                    accumulatedStatement = TES5ExpressionFactory.CreateArithmeticExpression(accumulatedStatement, TES5ArithmeticExpressionOperator.OPERATOR_ADD, objectCall);
                }
            }
            if (accumulatedStatement == null) { throw new NullableException(nameof(accumulatedStatement)); }
            return accumulatedStatement;
        }

        private TES5FunctionCodeBlock GetGetValueOfWornFormFunctionCodeBlock(ITES5Referencer calledOn, TES4Comment? comment)
        {
            TES5SignatureParameter slotMaskParameter = new TES5SignatureParameter("slotMask", TES5BasicType.T_INT, true);
            TES5FunctionCodeBlock functionCodeBlock = TES5FunctionCodeBlockFactory.Create(outerFunctionName, TES5BasicType.T_INT, [slotMaskParameter]);
            TES5ObjectCall getWornFormObjectCall = GetGetWornFormObjectCall(calledOn, TES5ReferenceFactory.CreateReferenceToVariableOrProperty(slotMaskParameter));
            TES5Reference wornFormVariableReference = TES5LocalVariableFactory.CreateWithInitializationAndAddToCodeScope(TES5BasicType.T_ARMOR, "wornForm", getWornFormObjectCall, functionCodeBlock.CodeScope);
            TES5IfElseChain ifWornFormEqualsNone = TES5IfElseFactory.CreateIfElseChain(TES5ExpressionFactory.CreateComparisonExpression(wornFormVariableReference, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, new TES5None()), functionCodeBlock.CodeScope.LocalScope);
            ifWornFormEqualsNone.IfClause.CodeScope.AddChunk(new TES5Return(new TES5Integer(0)));
            functionCodeBlock.AddChunk(ifWornFormEqualsNone);
            functionCodeBlock.AddChunk(new TES5Return(objectCallFactory.CreateObjectCall(wornFormVariableReference, innerFunctionName, comment: comment)));
            return functionCodeBlock;
        }

        private TES5ObjectCall GetGetWornFormObjectCall(ITES5Referencer calledOn, ITES5Value slotMask)
        {
            return objectCallFactory.CreateObjectCall(calledOn, "GetWornForm", new TES5ObjectCallArguments() { slotMask });
        }

        private TES5ObjectCallCustom GetGetValueOfWornFormObjectCall(TES5GlobalScope globalScope, int slotMask)
        {
            return TES5ObjectCallFactory.CreateObjectCallCustom(TES5ReferenceFactory.CreateReferenceToSelf(globalScope), outerFunctionName, TES5BasicType.T_INT, new TES5ObjectCallArguments() { new TES5Integer(slotMask) });
        }
    }
}
