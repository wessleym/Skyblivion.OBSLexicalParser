using Skyblivion.OBSLexicalParser.Builds;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Value;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Exceptions;
using Skyblivion.OBSLexicalParser.TES5.Factory;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Collections.Generic;

namespace Skyblivion.OBSLexicalParser.TES5.AST.Expression
{
    abstract class TES5BinaryExpression : ITES5Expression
    {
        public ITES5Value LeftValue { get; }
        public TES5ExpressionOperator Operator { get; }
        public ITES5Value RightValue { get; }
        public TES5BinaryExpression(ITES5Value leftValue, TES5ExpressionOperator op, ITES5Value rightValue)
        {
            this.LeftValue = leftValue;
            this.Operator = op;
            this.RightValue = rightValue;
        }

        private bool IsAffirmative()
        {
            // == false -> true false  -> false
            // == true  -> true true   -> true
            // != false -> false false -> true
            // != true  -> false true  -> false
            // ==  true  -> true  true true   -> true
            // == !true  -> true  false true  -> false
            // !=  true  -> false true true   -> false
            // != !false -> false false false -> false
            var leftBoolean = LeftValue as TES5Bool;
            var rightBoolean = RightValue as TES5Bool;
            if (leftBoolean != null || rightBoolean != null)
            {
                bool opEqual =
                    this.Operator == TES5ComparisonExpressionOperator.OPERATOR_EQUAL ? true :
                    this.Operator == TES5ComparisonExpressionOperator.OPERATOR_NOT_EQUAL ? false :
                    throw new InvalidOperationException("Invalid operator: " + this.Operator.Name);
                bool boolean = leftBoolean != null ? leftBoolean.Value : rightBoolean!.Value;
                TES5BinaryExpression? otherBinaryExpression = LeftValue as TES5BinaryExpression ?? RightValue as TES5BinaryExpression;
                bool otherBoolean = otherBinaryExpression == null || otherBinaryExpression.IsAffirmative();
                return opEqual == boolean == otherBoolean;
            }
            return true;
        }

        public string GetOutputSingle(bool allowNegation)
        {//This is an effort to reduce needless output (e.g., "False == True" -> "False").
            var leftBoolean = LeftValue as TES5Bool;
            var rightBoolean = RightValue as TES5Bool;
            if (leftBoolean != null || rightBoolean != null)
            {
                if (this.Operator == TES5LogicalExpressionOperator.OPERATOR_AND)
                {
                    if (leftBoolean != null && leftBoolean.Value)
                    {
                        return RightValue.OutputSingle;
                    }
                    if (rightBoolean != null && rightBoolean.Value)
                    {
                        return LeftValue.OutputSingle;
                    }
                    throw new ConversionException(typeof(TES5LogicalExpressionOperator).FullName + " unhandled");
                }
                if (this.Operator == TES5LogicalExpressionOperator.OPERATOR_OR)
                {
                    if (leftBoolean != null && !leftBoolean.Value)
                    {
                        return RightValue.OutputSingle;
                    }
                    if (rightBoolean != null && !rightBoolean.Value)
                    {
                        return LeftValue.OutputSingle;
                    }
                    throw new ConversionException(typeof(TES5LogicalExpressionOperator).FullName + " unhandled");
                }
                bool shouldBeTrue = this.IsAffirmative();
                var potentiallyNonBooleanValue = leftBoolean != null ? RightValue : LeftValue;
                var comparisonExpression = potentiallyNonBooleanValue as TES5ComparisonExpression;
                bool affirm = !allowNegation || shouldBeTrue;
                if (!affirm && comparisonExpression != null && (comparisonExpression.Operator == TES5ComparisonExpressionOperator.OPERATOR_EQUAL || comparisonExpression.Operator == TES5ComparisonExpressionOperator.OPERATOR_NOT_EQUAL))
                {
                    return TES5ExpressionFactory.CreateComparisonExpression(comparisonExpression.LeftValue, ((TES5ComparisonExpressionOperator)comparisonExpression.Operator).Flip(), comparisonExpression.RightValue).OutputSingle;
                }
                if (leftBoolean != null && rightBoolean != null)
                {
                    if (leftBoolean.AllowSimplification && rightBoolean.AllowSimplification)
                    {
                        return new TES5Bool(this.Operator == TES5ComparisonExpressionOperator.OPERATOR_EQUAL == leftBoolean.Value == rightBoolean.Value).OutputSingle;
                    }
                    if (leftBoolean.AllowSimplification)
                    {
                        affirm = !allowNegation || (this.Operator == TES5ComparisonExpressionOperator.OPERATOR_EQUAL == leftBoolean.Value);
                        return (affirm ? "" : "!") + rightBoolean.OutputSingle;
                    }
                    if (rightBoolean.AllowSimplification)
                    {
                        affirm = !allowNegation || (this.Operator == TES5ComparisonExpressionOperator.OPERATOR_EQUAL == rightBoolean.Value);
                        return (affirm ? "" : "!") + leftBoolean.OutputSingle;
                    }
                }
                else
                {
                    var binaryExpression = potentiallyNonBooleanValue as TES5BinaryExpression;
                    bool wrap = !affirm && (potentiallyNonBooleanValue as TES5LogicalExpression)?.LeftValue is TES5LogicalExpression;
                    return (affirm ? "" : "!") + (binaryExpression != null ? (wrap ? "(" : "") + binaryExpression.GetOutputSingle(false) + (wrap ? ")" : "") : potentiallyNonBooleanValue.OutputSingle);
                }
            }
            string leftOutput = this.LeftValue.OutputSingle;
            string rightOutput = this.RightValue.OutputSingle;
            if (this is TES5ArithmeticExpression && Operator == TES5ArithmeticExpressionOperator.OPERATOR_DIVIDE)
            {
                TES5IntegerOrFloat? leftIntOrFloat = LeftValue as TES5IntegerOrFloat;
                TES5IntegerOrFloat? rightIntOrFloat = RightValue as TES5IntegerOrFloat;
                if (leftIntOrFloat?.FloatValue % 1 == 0) { leftOutput += ".0"; }
                if (rightIntOrFloat?.FloatValue % 1 == 0) { rightOutput += ".0"; }
            }
            string combinedOutput = leftOutput + " " + this.Operator.Name + " " + rightOutput;//Recompute after changes caused by the above.
            //The below are not ideal. But the TES4 parser doesn't collect parentheses, and nothing before this point understands parentheses operators in arithmetic.
            //So I'm just writing special cases for these few occassions when they matter, which are all in Shivering Isles.
            if (this is TES5ArithmeticExpression arithmeticExpression)
            {
                //TES4SE08XedQuestScript.psc:
                if (combinedOutput == "RumbMin_p + Utility.RandomInt(0, 99) * RumbMax_p - RumbMin_p / 99.0")
                {
                    combinedOutput = "RumbMin_p + Utility.RandomInt(0, 99) * (RumbMax_p - RumbMin_p) / 99.0";
                }
                if (combinedOutput == "SFXmin_p + Utility.RandomInt(0, 99) * SFXmax_p - SFXmin_p / 99.0")
                {
                    combinedOutput = "SFXmin_p + Utility.RandomInt(0, 99) * (SFXmax_p - SFXmin_p) / 99.0";
                }
                if (combinedOutput == "timerMin_p + Utility.RandomInt(0, 99) * timerMax_p - timerMin_p / 99.0")
                {
                    combinedOutput = "timerMin_p + Utility.RandomInt(0, 99) * (timerMax_p - timerMin_p) / 99.0";
                }
                //TES4SE12GnarlOrderedScript.psc, TES4SE12GnarlScript.psc, TES4SE14AttackCountScript.psc, and TES4SEGnarlGrow.psc:
                if (combinedOutput == "1.5 - GrowTimer_p - 13 / 6.0")
                {
                    combinedOutput = "1.5 - (GrowTimer_p - 13) / 6.0";
                }
                if (arithmeticExpression.OutputParentheses)
                {
                    combinedOutput = "(" + combinedOutput + ")";
                }
            }
            if (this is TES5LogicalExpression)
            {
                //TES4SE14VoiceofSheogorathSpell.psc:
                if (combinedOutput == "self_p != PlayerRef && !self_p.IsDead() && !self_p.IsInFaction(NoWabbaFaction_p) && False || self_p.IsInCombat()")
                {
                    combinedOutput = "self_p != PlayerRef && !self_p.IsDead() && !self_p.IsInFaction(NoWabbaFaction_p) && (False || self_p.IsInCombat())";
                }
                //TES4CharGenQuest.psc
                if (combinedOutput == "CharacterGen_p.GetCurrentStageID() == 20 && CGMarkerCEmperor_p.GetDistance(PlayerRef) < 480 || CGMarkerC2Renote_p.GetDistance(PlayerRef) < 900")
                {
                    combinedOutput = "CharacterGen_p.GetCurrentStageID() == 20 && (CGMarkerCEmperor_p.GetDistance(PlayerRef) < 480 || CGMarkerC2Renote_p.GetDistance(PlayerRef) < 900)";
                }
                //TES4HackdirtMoslinsInnBedScript.psc
                if (combinedOutput == "PlayerRef.GetSleepState() > 2 && RentHackdirtMoslinsInn_p.GetValue() == 1 && attackRef_p == None && gamehour_p.GetValue() > 18 || gamehour_p.GetValue() < 6")
                {
                    combinedOutput = "PlayerRef.GetSleepState() > 2 && RentHackdirtMoslinsInn_p.GetValue() == 1 && attackRef_p == None && (gamehour_p.GetValue() > 18 || gamehour_p.GetValue() < 6)";
                }
                //TES4MQ13SoldierScript.psc
                if (combinedOutput == "MQ13_p.GetCurrentStageID() == 44 || MQ13_p.GetCurrentStageID() == 45 && MQ13_p.speechTimer_p <= 0 && doOnce_p == 0")
                {
                    combinedOutput = "(MQ13_p.GetCurrentStageID() == 44 || MQ13_p.GetCurrentStageID() == 45) && MQ13_p.speechTimer_p <= 0 && doOnce_p == 0";
                }
                //TES4MS10UlrichScript.psc
                if (combinedOutput == "MQ13_p.GetCurrentStageID() == 44 || MQ13_p.GetCurrentStageID() == 45 && MQ13_p.speechTimer_p <= 0 && MQ13doOnce_p == 0")
                {
                    combinedOutput = "(MQ13_p.GetCurrentStageID() == 44 || MQ13_p.GetCurrentStageID() == 45) && MQ13_p.speechTimer_p <= 0 && MQ13doOnce_p == 0";
                }
                //TES4MS94ImperialCaptainScript.psc, TES4OGImperialArcherScript.psc, TES4OGImperialSoldierScript.psc
                if (combinedOutput == "!IsDisabled() && MQ16_p.GetCurrentStageID() >= 100 || MS94_p.GetCurrentStageID() >= 90")
                {
                    combinedOutput = "!IsDisabled() && (MQ16_p.GetCurrentStageID() >= 100 || MS94_p.GetCurrentStageID() >= 90)";
                }
                //TES4OblivionGateRandomScript.psc
                if (combinedOutput == "MQ00_p.openGates_p < MQ00_p.maxOpenGates_p && IsDisabled() || MQ00_p.allowGatesToReopen_p == 1 && destroyed_p == 1")
                {
                    combinedOutput = "MQ00_p.openGates_p < MQ00_p.maxOpenGates_p && (IsDisabled() || (MQ00_p.allowGatesToReopen_p == 1 && destroyed_p == 1))";
                }
                //TES4SE06SCRIPT.psc
                if (combinedOutput == "SEKanehRef_p.IsInLocation(XPCylarne01Location_p) && SEKanehRef_p.GetDistance(PlayerRef) < 750 || SE06_p.IsStageDone(70)")
                {
                    combinedOutput = "SEKanehRef_p.IsInLocation(XPCylarne01Location_p) && (SEKanehRef_p.GetDistance(PlayerRef) < 750 || SE06_p.IsStageDone(70))";
                }
                //TES4SEHirrusClutumnusSCRIPT.psc
                if (combinedOutput == "hirrusDetected_p == 1 || hirrusDetectedRecently_p == 1 && GetDistance(PlayerRef) <= cowerDistance_p")
                {
                    combinedOutput = "(hirrusDetected_p == 1 || hirrusDetectedRecently_p == 1) && GetDistance(PlayerRef) <= cowerDistance_p";
                }
                //TES4MS04DoorScript.psc
                if (combinedOutput == "MS04_p.GetCurrentStageID() >= 40 && Gamehour_p.GetValue() >= 23 || Gamehour_p.GetValue() < 6")
                {
                    combinedOutput = "MS04_p.GetCurrentStageID() >= 40 && (Gamehour_p.GetValue() >= 23 || Gamehour_p.GetValue() < 6)";
                }
                //TES4MS06Script.psc
                if (combinedOutput == "GameHour_p.GetValue() <= 5 || GameHour_p.GetValue() >= 20 && EnableGhost_p == 0 && MS06_p.GetCurrentStageID() < 100")
                {
                    combinedOutput = "(GameHour_p.GetValue() <= 5 || GameHour_p.GetValue() >= 20) && EnableGhost_p == 0 && MS06_p.GetCurrentStageID() < 100";
                }
                //TES4DAClavicusDogScript.psc
                if (combinedOutput == "DAClavicusVile_p.GetCurrentStageID() >= 100 && DAClavicusDogStatueREF_p.dogtalk3_p == 2 || DAClavicusDogStatueREF_p.dogtalk3_p == 0")
                {
                    combinedOutput = "DAClavicusVile_p.GetCurrentStageID() >= 100 && (DAClavicusDogStatueREF_p.dogtalk3_p == 2 || DAClavicusDogStatueREF_p.dogtalk3_p == 0)";
                }
            }
            return combinedOutput;
        }

        public string OutputSingle => GetOutputSingle(true);

        public IEnumerable<string> Output => [OutputSingle];

        public abstract ITES5Type TES5Type { get; }
    }
}
