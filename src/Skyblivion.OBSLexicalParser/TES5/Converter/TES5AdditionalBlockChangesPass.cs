using Skyblivion.OBSLexicalParser.Builds;
using Skyblivion.OBSLexicalParser.TES4.AST.Block;
using Skyblivion.OBSLexicalParser.TES5.AST.Block;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Code.Branch;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Context;
using Skyblivion.OBSLexicalParser.TES5.Exceptions;
using Skyblivion.OBSLexicalParser.TES5.Factory;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Skyblivion.OBSLexicalParser.TES5.Converter
{
    class TES5AdditionalBlockChangesPass
    {
        private readonly TES5ObjectCallFactory objectCallFactory;
        private readonly TES5ReferenceFactory referenceFactory;
        public TES5AdditionalBlockChangesPass(TES5ObjectCallFactory objectCallFactory, TES5ReferenceFactory referenceFactory)
        {
            this.objectCallFactory = objectCallFactory;
            this.referenceFactory = referenceFactory;
        }

        public TES5CodeScope Modify(TES4CodeBlock block, List<ITES5CodeBlock> blockList, TES5FunctionScope blockFunctionScope, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            TES5CodeScope? returnCodeScope = null;
            //https://cs.elderscrolls.com/index.php?title=Begin
            //WTM:  Change:  Added:  I reorganized this method and forced each event to account for the first Oblivion parameter.
            bool accountedForParameter = false;
            switch (block.BlockType.ToLower())
            {
                case "gamemode":
                case "scripteffectupdate":
                    {
                        TES5ObjectCall registerForSingleUpdate = this.objectCallFactory.CreateRegisterForSingleUpdate(codeScope, globalScope);
                        codeScope.AddChunk(registerForSingleUpdate);
                        bool isQuest = globalScope.ScriptHeader.ScriptType.NativeType == TES5BasicType.T_QUEST;
                        bool isActiveMagicEffect = globalScope.ScriptHeader.ScriptType.NativeType == TES5BasicType.T_ACTIVEMAGICEFFECT;
                        if (isQuest || isActiveMagicEffect)
                        {
                            TES5EventCodeBlock eventCodeBlock = TES5BlockFactory.CreateEventCodeBlock(isQuest ? "OnInit" : "OnEffectStart");
                            Nullable<float> timerInterval = globalScope.GetTimerIntervalIfNoQuestDelayTime(out _);
                            if (timerInterval != null)
                            {
                                TES5ReferenceFactory.CreateTimerInterval(eventCodeBlock.CodeScope, timerInterval.Value);
                            }
                            eventCodeBlock.AddChunk(registerForSingleUpdate);
                            blockList.Add(eventCodeBlock);
                        }
                        break;
                    }

                case "menumode":
                    {
                        ITES5Value menuComparisonExpression = GetMenuComparisonExpression(block.BlockParameterList.Count > 0 ? int.Parse(block.BlockParameterList[0].BlockParameter) : null);
                        returnCodeScope = SetUpIfElseChain(blockFunctionScope, menuComparisonExpression, codeScope);
                        accountedForParameter = true;//Skyrim handles menus differently than Oblivion's MenuType.
                        break;
                    }

                case "onactivate":
                    {
                        TES5EventCodeBlock onLoadBlock = TES5BlockFactory.CreateEventCodeBlock("OnLoad");
                        TES5ObjectCall function = this.objectCallFactory.CreateObjectCall(TES5ReferenceFactory.CreateReferenceToSelf(globalScope), "BlockActivation");
                        onLoadBlock.AddChunk(function);
                        blockList.Add(onLoadBlock);
                        //WTM:  Change:  Added:  The following scripts erroneously add a parameter to their OnActivate block:
                        //MS11BradonCorpse, SE01WaitingRoomScript, SE02LoveLetterScript, SE08Xeddefen03DoorSCRIPT, SE08Xeddefen05DoorSCRIPT, SE32TombEpitaph01SCRIPT, SEHillofSuicidesSCRIPT, SEXidPuzButton1, SEXidPuzButton2, SEXidPuzButton3, SEXidPuzButton4, SEXidPuzButtonSCRIPT, SEXidPuzHungerSCRIPT, XPEbroccaCrematorySCRIPT
                        //But OnActivate does not take a parameter.  I'm trying to use the author's intended parameter instead of just ignoring it.
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akActivateRef", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }


                case "onactorequip":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, TES5LocalVariableParameterMeaning.CONTAINER, globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onadd":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akNewContainer", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onalarm":
                    {
                        TES5CodeScope newCodeScope = TES5CodeScopeFactory.CreateCodeScopeChild(codeScope.LocalScope);
                        newCodeScope.LocalScope.ParentScope = codeScope.LocalScope;
                        TES5Property isAlarmedProperty = TES5PropertyFactory.ConstructWithoutFormID("isAlarmed", TES5BasicType.T_BOOL, null);
                        isAlarmedProperty.Conditional = false;
                        TES5Reference isAlarmedReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(isAlarmedProperty);
                        TES5Reference wasAlarmedReference;
                        if (globalScope.AddPropertyIfNotExists(isAlarmedProperty))
                        {
                            wasAlarmedReference = TES5LocalVariableFactory.CreateWithInitializationAndAddToCodeScope(TES5BasicType.T_BOOL, "wasAlarmed", isAlarmedReference, newCodeScope);
                            newCodeScope.AddChunk(TES5VariableAssignationFactory.CreateAssignation(isAlarmedReference, this.objectCallFactory.CreateObjectCall(TES5ReferenceFactory.CreateReferenceToSelf(globalScope), "IsAlarmed")));
                            newCodeScope.AddChunk(this.objectCallFactory.CreateRegisterForSingleUpdate(newCodeScope, globalScope));
                        }
                        else
                        {
                            wasAlarmedReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(TES5LocalVariableFactory.Create(TES5BasicType.T_BOOL, "wasAlarmed"));
                        }
                        CreateAndAddIfElseChain(newCodeScope, TES5ExpressionFactory.CreateLogicalExpression
                        (
                            TES5ExpressionFactory.CreateTrueBooleanExpression(isAlarmedReference),
                            TES5LogicalExpressionOperator.OPERATOR_AND,
                            TES5ExpressionFactory.CreateFalseBooleanExpression(wasAlarmedReference)
                        ), codeScope);
                        codeScope.AddChunk(this.objectCallFactory.CreateObjectCall(TES5StaticReferenceFactory.Debug, "Trace", new TES5ObjectCallArguments() { new TES5String("This function does not account for OnAlarm's CrimeType or Criminal.") }));
                        returnCodeScope = newCodeScope;
                        accountedForParameter = true;
                        break;
                    }
                /*
                case "onalarm":
                {
    
                    this.skyrimGroupEventName = "onhit";
    
                    if (this.eventArgs[1] != 3) {
                        //Nothing eelse is supported really..
                        this.omit = true;
                        break;
                    }
    
                    branch = new TES4ConditionalBranch();
                    expression = new TES4Expression();
                    leftConstant = new TES4Constant("akAggressor", "ObjectReference");
                    //actionConstant        = new TES4Constant(this.eventArgs[1],"Package");
                    actionConstant = TES4Factories.createReference(this.eventArgs[2], this);
    
                    expression.left_side = leftConstant;
                    expression.right_side = actionConstant;
                    expression.comparision_operator = TES4Expression.COMPARISION_OPERATOR_EQUAL;
    
                    codeBlock = new TES4CodeBlock();
                    codeBlock.chunks = this.chunks;
    
                    branch.ifs[] = array(
                        "rawExpression" => "SCRIPT_GENERATED",
                        "expression" => expression,
                        "codeBlock" => codeBlock
                    );
                    this.chunks = new TES4ChunkContainer();
                    this.chunks.parent = this;
                    this.chunks.addChunk(branch);
    
                    break;
                }
                */

                case "ondeath":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akKiller", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "ondrop":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akOldContainer", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onequip":
                case "onunequip":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akActor", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onhit":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akAggressor", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onhitwith":
                    {
                        var firstParameter = block.BlockParameterList.FirstOrDefault();
                        if (firstParameter != null)
                        {
                            TES5LocalScope localScope = codeScope.LocalScope;
                            ITES5Referencer hitWithCriteria = this.referenceFactory.CreateReadReference(firstParameter.BlockParameter, globalScope, multipleScriptsScope, localScope);
                            bool isAmmo = TES5InheritanceGraphAnalyzer.IsTypeOrExtendsType(TES5BasicType.T_AMMO, hitWithCriteria.TES5Type);
                            if (isAmmo)
                            {
                                TES5EventCodeBlock onHitBlock = TES5BlockFactory.CreateEventCodeBlock("OnHit");
                                TES5Reference akProjectile = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(localScope.FunctionScope.GetParameter("akProjectile"));
                                TES5IfElseChain ifElseChain = TES5IfElseFactory.CreateIfElseChain(new TES5ComparisonExpression(akProjectile, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, objectCallFactory.CreateObjectCall(hitWithCriteria, "GetProjectile")), codeScope);
                                onHitBlock.AddChunk(ifElseChain);
                                returnCodeScope = onHitBlock.CodeScope;
                            }
                            else
                            {
                                TES5CodeScope newCodeScope = TES5CodeScopeFactory.CreateCodeScopeChild(codeScope.LocalScope);
                                TES5Reference akSource = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(localScope.FunctionScope.GetParameter("akSource"));
                                TES5ComparisonExpression hitWithEqualsSource = TES5ExpressionFactory.CreateComparisonExpression(akSource, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, hitWithCriteria);
                                newCodeScope.AddChunk(TES5IfElseFactory.CreateIfElseChain(hitWithEqualsSource, codeScope));
                                returnCodeScope = newCodeScope;
                            }
                        }
                        accountedForParameter = true;
                        break;
                    }

                case "onmagiceffecthit":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akEffect", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onpackagestart":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akNewPackage", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onpackagechange":
                case "onpackagedone":
                case "onpackageend":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akOldPackage", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onsell":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akSeller", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "onstartcombat":
                    {
                        TES5CodeScope newCodeScope = TES5CodeScopeFactory.CreateCodeScopeChild(codeScope.LocalScope);
                        TES5Reference lastCombatStateReference = globalScope.AddPropertyWithUniqueName("lastCombatState", TES5BasicType.T_INT);
                        TES5Reference lastCombatStateOld = TES5LocalVariableFactory.CreateWithInitializationAndAddToCodeScope(TES5BasicType.T_INT, "lastCombatStateOld", lastCombatStateReference, newCodeScope);
                        TES5Reference combatStateReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(newCodeScope.LocalScope.GetVariableOrParameter("aeCombatState"));
                        newCodeScope.AddChunk(TES5VariableAssignationFactory.CreateAssignation(lastCombatStateReference, combatStateReference));
                        TES5IfElseChain ifElseChain = TES5IfElseFactory.CreateIfElseChain
                        (
                            TES5ExpressionFactory.CreateLogicalExpression
                            (
                                TES5ExpressionFactory.CreateComparisonExpression(combatStateReference, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, new TES5Integer(1)),
                                TES5LogicalExpressionOperator.OPERATOR_AND,
                                TES5ExpressionFactory.CreateComparisonExpression(lastCombatStateOld, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, new TES5Integer(0))
                            ), SetUpIfElseChain(block, codeScope, blockFunctionScope, "akTarget", globalScope, multipleScriptsScope)
                        );
                        newCodeScope.AddChunk(ifElseChain);
                        returnCodeScope = newCodeScope;
                        accountedForParameter = true;
                        break;
                    }

                case "ontrigger":
                    {
                        returnCodeScope = SetUpIfElseChain(block, codeScope, blockFunctionScope, "akActivateRef", globalScope, multipleScriptsScope);
                        accountedForParameter = true;
                        break;
                    }

                case "ontriggeractor":
                    {
                        TES5LocalScope localScope = codeScope.LocalScope;
                        ITES5VariableOrProperty activator = localScope.GetVariableWithMeaning(TES5LocalVariableParameterMeaning.ACTIVATOR);
                        TES5CodeScope newCodeScope = TES5CodeScopeFactory.CreateCodeScopeChild(codeScope.LocalScope);
                        TES5Reference referenceToCastedVariable = TES5LocalVariableFactory.CreateWithInitializationAndAddToCodeScope(TES5BasicType.T_ACTOR, "akAsActor", activator, newCodeScope);
                        TES5ComparisonExpression expression = TES5ExpressionFactory.CreateComparisonExpression(referenceToCastedVariable, TES5ComparisonExpressionOperator.OPERATOR_NOT_EQUAL, new TES5None());
                        TES5CodeScope outerBranchCode = TES5CodeScopeFactory.CreateCodeScopeChild(newCodeScope.LocalScope);
                        outerBranchCode.LocalScope.CopyVariablesFrom(localScope);
                        var firstParameter = block.BlockParameterList.FirstOrDefault();
                        if (firstParameter != null)
                        {
                            ITES5Referencer targetActor = this.referenceFactory.CreateReadReference(firstParameter.BlockParameter, globalScope, multipleScriptsScope, localScope);
                            TES5ComparisonExpression interExpression = TES5ExpressionFactory.CreateComparisonExpression(TES5ReferenceFactory.CreateReferenceToVariableOrProperty(activator), TES5ComparisonExpressionOperator.OPERATOR_EQUAL, targetActor);
                            outerBranchCode.AddChunk(TES5IfElseFactory.CreateIfElseChain(interExpression, codeScope));
                        }
                        else
                        {
                            outerBranchCode.AddChunks(codeScope.CodeChunks);
                        }
                        newCodeScope.AddChunk(TES5IfElseFactory.CreateIfElseChain(expression, outerBranchCode));
                        returnCodeScope = newCodeScope;
                        accountedForParameter = true;
                        break;
                    }

                case "onload":
                case "onreset":
                case "ontriggermob":
                case "scripteffectstart":
                case "scripteffectfinish":
                    {
                        break;
                    }
                default:
                    {
                        throw new InvalidOperationException(block.BlockType + " not found.");
                    }
            }
            if (!accountedForParameter)
            {
                var firstParameter = block.BlockParameterList.FirstOrDefault();
                if (firstParameter != null)
                {
                    throw new ConversionException("Parameter not accounted for in " + block.BlockType + ":  " + firstParameter.BlockParameter);
                }
            }
            if (returnCodeScope == null) { returnCodeScope = codeScope; }
            return returnCodeScope;
        }

        private static void CreateAndAddIfElseChain(TES5CodeScope outerCodeScope, ITES5Value expression, TES5CodeScope innerCodeScope)
        {
            outerCodeScope.AddChunk(TES5IfElseFactory.CreateIfElseChain(expression, innerCodeScope));
        }
        private static TES5CodeScope SetUpIfElseChain(TES5FunctionScope blockFunctionScope, ITES5Value expression, TES5CodeScope innerCodeScope)
        {
            TES5CodeScope outerCodeScope = TES5CodeScopeFactory.CreateCodeScopeChild(innerCodeScope.LocalScope);
            innerCodeScope.LocalScope.ParentScope = outerCodeScope.LocalScope;
            CreateAndAddIfElseChain(outerCodeScope, expression, innerCodeScope);
            return outerCodeScope;
        }
        private TES5CodeScope SetUpIfElseChain(TES4CodeBlock block, TES5CodeScope codeScope, TES5FunctionScope blockFunctionScope, ITES5VariableOrProperty variable, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            var firstParameter = block.BlockParameterList.FirstOrDefault();
            if (firstParameter == null)
            {
                return codeScope;
            }
            TES5Reference variableReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(variable);
            TES5LocalScope localScope = codeScope.LocalScope;
            ITES5Referencer firstVariableReference = this.referenceFactory.CreateReadReference(firstParameter.BlockParameter, globalScope, multipleScriptsScope, localScope);
            TES5ComparisonExpression expression = TES5ExpressionFactory.CreateComparisonExpression(variableReference, TES5ComparisonExpressionOperator.OPERATOR_EQUAL, firstVariableReference);
            return SetUpIfElseChain(blockFunctionScope, expression, codeScope);
        }
        private TES5CodeScope SetUpIfElseChain(TES4CodeBlock block, TES5CodeScope codeScope, TES5FunctionScope blockFunctionScope, string variable, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            return SetUpIfElseChain(block, codeScope, blockFunctionScope, codeScope.LocalScope.GetVariableOrParameter(variable), globalScope, multipleScriptsScope);
        }
        private TES5CodeScope SetUpIfElseChain(TES4CodeBlock block, TES5CodeScope codeScope, TES5FunctionScope blockFunctionScope, TES5LocalVariableParameterMeaning meaning, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            return SetUpIfElseChain(block, codeScope, blockFunctionScope, codeScope.LocalScope.GetVariableWithMeaning(meaning), globalScope, multipleScriptsScope);
        }

        private ITES5Value GetMenuComparisonExpression(Nullable<int> menuModeArgument)
        {
            if (menuModeArgument == null)
            {
                return new TES5Bool(true);
            }
            string? isMenuOpenArgument =
                menuModeArgument == 1 ? "MessageBoxMenu" :
                menuModeArgument == 1002 ? "InventoryMenu" :
                menuModeArgument == 1012 ? "Sleep/Wait Menu" :
                menuModeArgument == 1014 ? "Lockpicking Menu" :
                menuModeArgument == 1022 ? "MagicMenu" :
                menuModeArgument == 1023 ? "MapMenu" :
                menuModeArgument == 1030 ? "ClassMenu"/*Skyrim has no class menu, so the generated Papyrus will always return false.*/ :
                menuModeArgument == 1034 ? "PersuasionMenu"/*Skyrim has no persuasion menu, so the generated Papyrus will always return false.*/ :
                menuModeArgument == 1040 ? "Crafting Menu" :
                throw new InvalidOperationException("Unknown " + nameof(menuModeArgument) + ": " + menuModeArgument);
            TES5ObjectCall objectCall = this.objectCallFactory.CreateObjectCall(TES5StaticReferenceFactory.UI, "IsMenuOpen", arguments: [new TES5String(isMenuOpenArgument)]);
            return TES5ExpressionFactory.CreateTrueBooleanExpression(objectCall);
        }
    }
}