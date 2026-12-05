using Skyblivion.ESReader;
using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES4.Context;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Value;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Exceptions;

namespace Skyblivion.OBSLexicalParser.TES5.Factory
{
    internal class SpeedMultFactory
    {
        private readonly TES5ObjectCallFactory objectCallFactory;
        private readonly ESMAnalyzer esmAnalyzer;
        public SpeedMultFactory(TES5ObjectCallFactory objectCallFactory, ESMAnalyzer esmAnalyzer)
        {
            this.objectCallFactory = objectCallFactory;
            this.esmAnalyzer = esmAnalyzer;
        }

        private const int speedMultAtNormal = 100;
        private const float carryWeightNudge = .1f;

        private static int GetWalkSpeedAtZeroSpeedAttribute(ESRecord? creature) { return creature == null ? 90 : 5; }
        private static float GetWalkSpeedPerPointAttributePoint(ESRecord? creature) { return (creature == null ? (130 - 90) : (300 - 5)) / 100f; }
        private static float GetNormalWalkSpeed(ESRecord? creature)
        {
            int normalWalkSpeed = creature != null ? creature.GetSubrecord("DATA").Bytes[16] : 40;
            return GetWalkSpeedAtZeroSpeedAttribute(creature) + GetWalkSpeedPerPointAttributePoint(creature) * normalWalkSpeed;
        }

        private static TES5ArithmeticExpression CreateArithmeticExpression(ITES5Value walkSpeed, ESRecord? creature)
        {
            return TES5ExpressionFactory.CreateArithmeticExpression(
                new TES5Integer(speedMultAtNormal),
                TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY,
                    TES5ExpressionFactory.CreateArithmeticExpression(
                        walkSpeed,
                        TES5ArithmeticExpressionOperator.OPERATOR_DIVIDE,
                        new TES5Float(GetNormalWalkSpeed(creature))
                        )
                );
        }

        private TES5CodeChunkCollection CreateCodeChunks(ITES5Referencer calledOn, string newFunctionName, TES4Function function, ITES5Value speedMult)
        {
            return new TES5CodeChunkCollection()
            {
                objectCallFactory.CreateObjectCall(calledOn, newFunctionName, new TES5ObjectCallArguments() { new TES5String("SpeedMult"), speedMult }, function.Comment),
                // A SpeedMult change is applied only when the actor's carry weight changes (or it next starts or stops sprinting or walking).
                // The carry weight is modified to apply the SpeedMult change immediately.
                objectCallFactory.CreateObjectCall(calledOn, "ModActorValue", new TES5ObjectCallArguments() { new TES5String("CarryWeight"), new TES5Float(carryWeightNudge) }, null),
                objectCallFactory.CreateObjectCall(calledOn, "ModActorValue", new TES5ObjectCallArguments() { new TES5String("CarryWeight"), new TES5Float(-carryWeightNudge) }, null)
            };
        }

        private TES5CodeChunkCollection CreateCodeChunks(ITES5Value walkSpeed, ESRecord? creature, ITES5Referencer calledOn, string newFunctionName, TES4Function function)
        {
            TES5ArithmeticExpression newArgument = CreateArithmeticExpression(walkSpeed, creature);
            return CreateCodeChunks(calledOn, newFunctionName, function, newArgument);
        }

        private ESRecord? GetCreatureRecord(ITES5Referencer calledOn)
        {
            if (TES5PlayerReference.EqualsPlayer(calledOn))
            {
                return null;
            }
            if (calledOn.ReferencesTo != null && calledOn.ReferencesTo.ReferenceEDID != null)
            {
                ESRecord? recordByEDID = esmAnalyzer.TryGetRecordByEDIDAndFollowNAME(calledOn.ReferencesTo.ReferenceEDID, true);
                if (recordByEDID != null && recordByEDID.RecordType == TES4RecordType.SCPT)
                {
                    ESRecord[] recordsBySCRI = esmAnalyzer.GetRecordsBySCRI(recordByEDID.FormID);
                    if (recordsBySCRI.Length != 1)
                    {
                        throw new ConversionException("recordsBySCRI (" + recordByEDID.FormID + ") should have Length of 1 but instead was " + recordsBySCRI.Length + ".");
                    }
                    if (recordsBySCRI[0].RecordType == TES4RecordType.CREA)
                    {
                        return recordsBySCRI[0];
                    }
                }
            }
            return null;
        }

        public TES5CodeChunkCollection CreateSetActorValueCodeChunks(ITES5Referencer calledOn, ITES5Value newSpeedAttribute, TES4Function function)
        {
            ESRecord? creature = GetCreatureRecord(calledOn);
            TES5ArithmeticExpression walkSpeed = TES5ExpressionFactory.CreateArithmeticExpression(
                new TES5Integer(GetWalkSpeedAtZeroSpeedAttribute(creature)),
                TES5ArithmeticExpressionOperator.OPERATOR_ADD,
                TES5ExpressionFactory.CreateArithmeticExpression(
                    new TES5Float(GetWalkSpeedPerPointAttributePoint(creature)),
                    TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY,
                    newSpeedAttribute),
                outputParentheses: true
            );
            return CreateCodeChunks(walkSpeed, creature, calledOn, "SetActorValue", function);
        }

        public TES5CodeChunkCollection CreateModActorValueCodeChunks(ITES5Referencer calledOn, TES4Function function, ITES5Value newSpeedAttribute)
        {
            ESRecord? creature = GetCreatureRecord(calledOn);
            TES5ArithmeticExpression walkSpeed = TES5ExpressionFactory.CreateArithmeticExpression(
                new TES5Float(GetWalkSpeedPerPointAttributePoint(creature)),
                TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY,
                newSpeedAttribute
            );
            return CreateCodeChunks(walkSpeed, creature, calledOn, "ModActorValue", function);
        }

        public TES5ArithmeticExpression CreateGetActorValue(ITES5Referencer calledOn, bool useBase)
        {
            ESRecord? creature = GetCreatureRecord(calledOn);
            TES5ObjectCall getActorValue = objectCallFactory.CreateObjectCall(calledOn, useBase ? "GetBaseActorValue" : "GetActorValue", new TES5ObjectCallArguments() { new TES5String("SpeedMult") });
            return TES5ExpressionFactory.CreateArithmeticExpression(
                TES5ExpressionFactory.CreateArithmeticExpression(
                    TES5ExpressionFactory.CreateArithmeticExpression(
                        TES5ExpressionFactory.CreateArithmeticExpression(
                            getActorValue,
                            TES5ArithmeticExpressionOperator.OPERATOR_DIVIDE,
                            new TES5Integer(speedMultAtNormal)
                        ),
                        TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY,
                        new TES5Float(GetNormalWalkSpeed(creature))
                    ),
                    TES5ArithmeticExpressionOperator.OPERATOR_SUBSTRACT,
                    new TES5Integer(GetWalkSpeedAtZeroSpeedAttribute(creature)),
                    outputParentheses: true
                ),
                TES5ArithmeticExpressionOperator.OPERATOR_DIVIDE,
                new TES5Float(GetWalkSpeedPerPointAttributePoint(creature))
            );
        }
    }
}
