namespace Skyblivion.OBSLexicalParser.TES5.Factory.Functions
{
    class GetBaseActorValueFactory : GetActorValueOrBaseActorValueFactory
    {
        public GetBaseActorValueFactory(TES5ObjectCallFactory objectCallFactory, TES5ReferenceFactory referenceFactory, SpeedMultFactory speedMultFactory)
            : base(referenceFactory, objectCallFactory, speedMultFactory, "GetBaseActorValue") { }
    }
}