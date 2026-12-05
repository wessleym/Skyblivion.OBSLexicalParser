using Skyblivion.OBSLexicalParser.TES4.AST.Value.FunctionCall;
using Skyblivion.OBSLexicalParser.TES4.Context;
using Skyblivion.OBSLexicalParser.TES5.AST.Code;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Scope;
using Skyblivion.OBSLexicalParser.TES5.AST.Value.Primitive;
using System;
using System.Buffers.Binary;

namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class IsSpellTargetFactory : IFunctionFactory
    {
        private readonly TES5ReferenceFactory referenceFactory;
        private readonly TES5ObjectCallFactory objectCallFactory;
        private readonly TES5ObjectCallArgumentsFactory objectCallArgumentsFactory;
        private readonly ESMAnalyzer esmAnalyzer;
        public IsSpellTargetFactory(TES5ReferenceFactory referenceFactory, TES5ObjectCallFactory objectCallFactory, TES5ObjectCallArgumentsFactory objectCallArgumentsFactory, ESMAnalyzer esmAnalyzer)
        {
            this.referenceFactory = referenceFactory;
            this.objectCallFactory = objectCallFactory;
            this.objectCallArgumentsFactory = objectCallArgumentsFactory;
            this.esmAnalyzer = esmAnalyzer;
        }

        public ITES5CodeChunk ConvertFunction(ITES5Referencer calledOn, TES4Function function, TES5CodeScope codeScope, TES5GlobalScope globalScope, TES5MultipleScriptsScope multipleScriptsScope)
        {
            string argument = function.Arguments[0].StringValue;
            var record = esmAnalyzer.GetRecordByEDIDInTES4Collection(argument);
            var spit = record.GetSubrecord("SPIT").Bytes;
            uint spitType = BinaryPrimitives.ReadUInt32LittleEndian(spit.AsSpan(0, 4));
            bool isDiseaseOrAbility = spitType == 1 || spitType == 4;
            if (isDiseaseOrAbility)
            {
                TES5ObjectCallArguments newArgs = objectCallArgumentsFactory.CreateArgumentList(function.Arguments, codeScope, globalScope, multipleScriptsScope);
                return this.objectCallFactory.CreateObjectCall(calledOn, "HasSpell", newArgs, comment: function.Comment);
            }
            ITES5Referencer spell = this.referenceFactory.CreateReadReference(argument, globalScope, multipleScriptsScope, codeScope.LocalScope);
            TES5ObjectCall getNthEffectMagicEffect = this.objectCallFactory.CreateObjectCall(spell, "GetNthEffectMagicEffect", new TES5ObjectCallArguments() { new TES5Integer(0) });
            return this.objectCallFactory.CreateObjectCall(calledOn, "HasMagicEffect", new TES5ObjectCallArguments() { getNthEffectMagicEffect }, comment: function.Comment);
        }
    }
}