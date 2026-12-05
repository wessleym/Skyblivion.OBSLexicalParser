using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Block;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Code.Branch;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Context;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System.Collections.Generic;
using System.Linq;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    internal class GetContainerOrGetActionRefFactory : IFunctionFactory
    {
        private readonly TES5LocalVariableParameterMeaning parameterMeaning;
        private readonly TES5Property lastValueProperty;
        public GetContainerOrGetActionRefFactory(TES5LocalVariableParameterMeaning parameterMeaning, TES5Property lastValueProperty)
        {
            this.parameterMeaning = parameterMeaning;
            this.lastValueProperty = lastValueProperty;
        }

        public ITES5CodeChunk ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            TES5SignatureParameter? parameter = codeScope.TryGetFunctionParameterByMeaning(parameterMeaning);
            if (parameter != null)
            {
                return TES5ReferenceFactory.CreateReferenceToVariableOrProperty(parameter);
            }
            return TES5ReferenceFactory.CreateReferenceToVariableOrProperty(lastValueProperty);
        }

        private static void AddBlockIfNeeded(IEnumerable<ITES5CodeBlock> blocks, TES5Property lastValueProperty, string eventName, TES5GlobalScope globalScope, string eventParameterName, TES5LocalScope localScope, List<ITES5CodeBlock> destinationBlocks)
        {
            if (blocks.SelectMany(b => b.Output).Any(o => o.Contains(lastValueProperty.Name)))//Not ideal
            {
                //Set lastValueProperty = akNewX in OnEvent block
                TES5EventCodeBlock eventBlock = TES5BlockFactory.CreateEventCodeBlock(eventName);
                globalScope.AddPropertyIfNotExists(lastValueProperty);
                TES5Reference lastValuePropertyReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(lastValueProperty);
                TES5SignatureParameter eventParameter = eventBlock.FunctionScope.GetParameter(eventParameterName);
                TES5Reference parameterReference = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(eventParameter);
                TES5VariableAssignation assignation = TES5VariableAssignationFactory.CreateAssignation(lastValuePropertyReference, parameterReference);
                if (lastValueProperty == GetActionRefFactory.LastActionRefProperty)
                {//Ensure the property is an Actor.
                    TES5Reference parameterAsActor = TES5ReferenceFactory.CreateReferenceToVariableOrProperty(eventParameter);
                    parameterAsActor.ManualCastTo = TES5BasicType.T_ACTOR;
                    TES5IfElseChain ifElseChain = TES5IfElseFactory.CreateIfElseChain(TES5ExpressionFactory.CreateComparisonExpression(parameterAsActor, TES5ComparisonExpressionOperator.OPERATOR_NOT_EQUAL, new TES5None()), localScope);
                    ifElseChain.IfClause.CodeScope.AddChunk(assignation);
                    eventBlock.CodeScope.AddChunk(ifElseChain);
                }
                else
                {
                    eventBlock.CodeScope.AddChunk(assignation);
                }
                destinationBlocks.Add(eventBlock);
            }
        }

        public static void AddBlocksIfNeeded(IReadOnlyCollection<ITES5CodeBlock> blocks, TES5LocalScope localScope, TES5GlobalScope globalScope, List<ITES5CodeBlock> destinationBlocks)
        {
            AddBlockIfNeeded(blocks, GetActionRefFactory.LastActionRefProperty, "OnTriggerEnter", globalScope, "akActivateRef", localScope, destinationBlocks);
            AddBlockIfNeeded(blocks, GetContainerFactory.LastContainerProperty, "OnContainerChanged", globalScope, "akNewContainer", localScope, destinationBlocks);
        }
    }
}
