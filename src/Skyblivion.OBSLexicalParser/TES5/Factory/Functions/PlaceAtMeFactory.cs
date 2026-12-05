using Skyblivion.ESReader.Extensions;
using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression;
using Skyblivion.OBSLexicalParser.TES5.AST.Expression.Operators;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    internal class PlaceAtMeFactory : IFunctionFactory
    {
        private readonly TES5ObjectCallFactory objectCallFactory;
        private readonly TES5ObjectCallArgumentsFactory objectCallArgumentsFactory;
        private readonly Dictionary<TES5CodeScope, List<string>> discriminatorsByCodeScope;
        public PlaceAtMeFactory(TES5ObjectCallFactory objectCallFactory, TES5ObjectCallArgumentsFactory objectCallArgumentsFactory)
        {
            this.objectCallFactory = objectCallFactory;
            this.objectCallArgumentsFactory = objectCallArgumentsFactory;
            discriminatorsByCodeScope = new Dictionary<TES5CodeScope, List<string>>();
        }

        //Because local variables are not added to code scopes in this factory, I have to keep track of variable names.
        private string GetDiscriminator(ITES5Referencer calledOn, TES5CodeScope codeScope)
        {
            var discriminators = discriminatorsByCodeScope.GetOrAddNewIfNotContainsKey(codeScope);
            string baseDiscriminator = calledOn.Name.Replace("(", "").Replace(")", "");
            for (int i = 1; true; i++)
            {
                string discriminator = baseDiscriminator + (i == 1 ? "" : "_" + i);
                if (!discriminators.Contains(discriminator))
                {
                    discriminators.Add(discriminator);
                    return discriminator;
                }
            }
        }

        public ITES5CodeChunk ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            TES5ObjectCallArguments arguments = objectCallArgumentsFactory.CreateArgumentList(function.Arguments.Take(2).ToArray(), codeScope, globalScope, multipleScriptsScope);
            bool moreThanTwoArguments = function.Arguments.Count > 2;
            Nullable<int> distance = moreThanTwoArguments ? int.Parse(function.Arguments[2].StringValue) : null;
            bool needsExtraCalls = moreThanTwoArguments && distance!.Value != 0;
            if (needsExtraCalls)
            {
                arguments.Add(new TES5Bool(false));//abForcePersist
                arguments.Add(new TES5Bool(true));//abInitiallyDisabled
            }
            TES5ObjectCall placeAtMe = objectCallFactory.CreateObjectCall(calledOn, "PlaceAtMe", arguments, comment: function.Comment);
            if (!needsExtraCalls)
            {
                return placeAtMe;
            }
            int oblivionDirection = int.Parse(function.Arguments[3].StringValue);
            int skyrimDirection = oblivionDirection == 0 ? 0 : oblivionDirection == 1 ? 180 : oblivionDirection == 2 ? -90 : 90;
            string discriminator = GetDiscriminator(calledOn, codeScope);
            var (placedReference, placedInitialization) = TES5LocalVariableFactory.CreateWithInitialization(TES5BasicType.T_OBJECTREFERENCE, discriminator + "Placed", placeAtMe);
            TES5ObjectCall getAngleZ = objectCallFactory.CreateObjectCall(calledOn, "GetAngleZ");
            var (headingReference, headingInitialization) = TES5LocalVariableFactory.CreateWithInitialization(TES5BasicType.T_FLOAT, discriminator + "Heading", TES5ExpressionFactory.CreateArithmeticExpression(getAngleZ, TES5ArithmeticExpressionOperator.OPERATOR_ADD, new TES5Integer(skyrimDirection)));
            TES5ArithmeticExpression afXOffset = TES5ExpressionFactory.CreateArithmeticExpression(new TES5Integer(distance!.Value), TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY, objectCallFactory.CreateObjectCall(TES5StaticReferenceFactory.Math, "Sin", new TES5ObjectCallArguments() { headingReference }));
            TES5ArithmeticExpression afYOffset = TES5ExpressionFactory.CreateArithmeticExpression(new TES5Integer(distance.Value), TES5ArithmeticExpressionOperator.OPERATOR_MULTIPLY, objectCallFactory.CreateObjectCall(TES5StaticReferenceFactory.Math, "Cos", new TES5ObjectCallArguments() { headingReference }));
            TES5Float afZOffset = new TES5Float(0);
            TES5ObjectCall moveTo = objectCallFactory.CreateObjectCall(placedReference, "MoveTo", new TES5ObjectCallArguments() { calledOn, afXOffset, afYOffset, afZOffset });
            TES5ObjectCall enable = objectCallFactory.CreateObjectCall(placedReference, "Enable");
            TES5CodeChunkCollection codeChunks = new TES5CodeChunkCollection()
            {
                placedInitialization,
                headingInitialization,
                moveTo,
                enable
            };
            return codeChunks;
        }
    }
}
