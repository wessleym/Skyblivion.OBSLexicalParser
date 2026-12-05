using Skyblivion.ESReader;
using Skyblivion.ESReader.Extensions;
using Skyblivion.OBSLexicalParser.Data;
using Skyblivion.OBSLexicalParser.TES5.AST;
using Skyblivion.OBSLexicalParser.TES5.AST.Object;
using Skyblivion.OBSLexicalParser.TES5.AST.Property;
using Skyblivion.OBSLexicalParser.TES5.Context;
using Skyblivion.OBSLexicalParser.TES5.Exceptions;
using Skyblivion.OBSLexicalParser.TES5.Factory;
using Skyblivion.OBSLexicalParser.TES5.Types;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;

namespace Skyblivion.OBSLexicalParser.TES4.Context
{
    /*
     * Class ESMAnalyzer
     *
     * Answers the questions regarding the context within the binary data file
     * Acts as a legacy adapter interface between ScriptConverter and ESReader
     *
     */
    class ESMAnalyzer : IDisposable
    {
        private readonly TES5ScriptHeaderFactory scriptHeaderFactory;
        private Lazy<ESCollection>? esmLazy = null;
        private ESCollection ESM { get { if (esmLazy == null) { throw new NullableException(nameof(esmLazy)); } return esmLazy.Value; } }
        private readonly Lazy<Dictionary<string, TES5BasicType>> scriptTypesLazy;
        private Dictionary<string, TES5BasicType> ScriptTypes => scriptTypesLazy.Value;
        private readonly Lazy<TES5GlobalVariableCollection> globalVariablesLazy;
        public TES5GlobalVariableCollection GlobalVariables => globalVariablesLazy.Value;
        private readonly Dictionary<string, ITES5Type> edidLowerCache = new Dictionary<string, ITES5Type>(StringComparer.OrdinalIgnoreCase);
        private ESMAnalyzer(TES5ScriptHeaderFactory scriptHeaderFactory, Func<ESCollection> tes4CollectionFactory, bool loadLazily)
        {
            this.scriptHeaderFactory = scriptHeaderFactory;
            esmLazy = new Lazy<ESCollection>(tes4CollectionFactory);
            scriptTypesLazy = new Lazy<Dictionary<string, TES5BasicType>>(GetScriptTypes);
            globalVariablesLazy = new Lazy<TES5GlobalVariableCollection>(GetGlobalVariables);
            if (!loadLazily) { LoadLazyObjects(); }
        }
        private ESMAnalyzer(TES5ScriptHeaderFactory scriptHeaderFactory, ESCollection tes4Collection)
            : this(scriptHeaderFactory, () => tes4Collection, false) { }
        private ESMAnalyzer(TES5ScriptHeaderFactory scriptHeaderFactory, bool loadLazily)
            : this(scriptHeaderFactory, () => GetESM(), loadLazily) { }

        public static ESMAnalyzer Load(TES5ScriptHeaderFactory scriptHeaderFactory)
        {
            return new ESMAnalyzer(scriptHeaderFactory, false);
        }
        public static ESMAnalyzer Load(TES5ScriptHeaderFactory scriptHeaderFactory, ESCollection tes4Collection)
        {
            return new ESMAnalyzer(scriptHeaderFactory, tes4Collection);
        }

        private static ESCollection GetESM()
        {
            return ESCollectionFactory.Create(DataDirectory.ESMDirectoryPath, DataDirectory.TES4GameFileName);
        }

        private Dictionary<string, TES5BasicType> GetScriptTypes()
        {
            Dictionary<string, TES5BasicType> scriptTypes = new Dictionary<string, TES5BasicType>(StringComparer.OrdinalIgnoreCase);
            IEnumerable<ESRecord> scpts = ESM.GetGrupRecords(TES4RecordType.SCPT);
            foreach (ESRecord scpt in scpts)
            {
                byte[] schr = scpt.GetSubrecord("SCHR").Bytes;
                string edid = scpt.GetSubrecord("EDID").ToStringTrim();
                if (edid == "") { throw new InvalidOperationException("EDID was empty."); }//WTM:  Note:  I doubt this will ever happen.
                uint schrType = BinaryPrimitives.ReadUInt32LittleEndian(schr.AsSpan(16, 4));
                TES5BasicType scriptType;
                bool isObject = schrType == 0;
                bool isQuest = schrType == 1;
                bool isActiveMagicEffect = schrType == 0x100;
                if (isQuest)
                {
                    scriptType = TES5BasicType.T_QUEST;
                }
                else if (isActiveMagicEffect)
                {
                    scriptType = TES5BasicType.T_ACTIVEMAGICEFFECT;
                }
                else if (isObject)
                {
                    ESRecord[] tes4Records = GetRecordsBySCRI(scpt.FormID);
                    TES5BasicType? scriptTypeNullable = GetActorOrObjectReferenceTypeByRecords(tes4Records);
                    if (scriptTypeNullable == null) { continue; }
                    scriptType = scriptTypeNullable;
                    /*
                    //WTM:  Change:  Added:
                    //The below Oblivion script files do not exist.
                    //Compilation will fail for any script that tries to declare properties by these names.
                    if (edid == "DAPeryiteDoorToTamrielSCRIPT" || edid == "MillonaUmbranoxScript" || edid == "SE11bQuestScript" || edid == "SE36QuestScript")
                    {//Instead, I replace them with their native types.
                        scriptType = scriptType.NativeType;
                    }
                    */
                }
                else
                {
                    throw new InvalidOperationException("Unknown SCHR type: " + schrType);
                }
                scriptTypes.Add(edid, scriptType);
            }
            return scriptTypes;
        }

        private TES5GlobalVariableCollection GetGlobalVariables()
        {
            List<TES5GlobalVariable> globalArray = new List<TES5GlobalVariable>();
            IEnumerable<ESRecord> globals = ESM.GetGrupRecords(ESRecordType.GLOB);
            foreach (ESRecord global in globals)
            {
                string edid = global.GetSubrecord("EDID").ToStringTrim();
                globalArray.Add(new TES5GlobalVariable(edid));
            }

            /*
             * Hacky - add infamy into the globals array
             * Probably we should extract this from this class and put this into other place
             */
            globalArray.Add(new TES5GlobalVariable("Infamy"));
            return new TES5GlobalVariableCollection(globalArray);
        }

        /*
         * This loads the lazies so that ESM data will be immediately available later.
         * If this method isn't called, the first attempt to access these properties will result in loading the ESM, which is time consuming.
        */
        private void LoadLazyObjects()
        {
            _ = ScriptTypes;
            _ = GlobalVariables;
        }

        public ESRecord? TryGetRecordByEDIDInTES4Collection(string edid)
        {
            return ESM.TryGetRecordByEDID(edid);
        }
        public ESRecord GetRecordByEDIDInTES4Collection(string edid)
        {
            return ESM.GetRecordByEDID(edid);
        }

        public ESRecord GetRecordByFormID(int formID)
        {
            return ESM.GetRecordByFormID(formID);
        }

        public string? GetEDIDByFormIDNullable(int formID)
        {
            return ESM.GetEDIDByFormIDNullable(formID);
        }

        public string GetEDIDByFormID(int formID)
        {
            return ESM.GetEDIDByFormID(formID);
        }

        public ESRecord[] GetRecordsBySCRI(int formID)
        {
            return ESM.GetRecordsBySCRI(formID);
        }

        public IEnumerable<ESRecord> GetRecords()
        {
            return ESM;
        }

        /*
             * @throws ConversionException
        */
        private TES5BasicType? TryGetTypeByEDID(string edid, bool throwException)
        {
            ESRecord? record = TryGetRecordByEDIDInTES4Collection(edid);
            if (record == null)
            {
                //WTM:  Change:  Special Cases:
                //These EDIDs can't be found, so I've written them into the code.
                if (edid == "SE02FIN") { return TES5BasicType.T_QUEST; }
                //if (edid == "LvlSpell") { return TES5BasicType.T_SPELL; }
                //if (edid == "GatekeeperRef") { return TES5BasicType.T_ACTOR; }
                if (throwException)
                {
                    throw new ConversionException("Cannot find type for EDID " + edid);
                }
                return null;
            }
            return TypeMapper.GetTES5BasicType(record.RecordType);
        }
        public TES5BasicType? TryGetTypeByEDID(string edid)
        {
            return TryGetTypeByEDID(edid, false);
        }
        public TES5BasicType GetTypeByEDID(string edid)
        {
            return TryGetTypeByEDID(edid, true)!;
        }

        private static TES5BasicType? GetCommonBaseTES5Type(IReadOnlyList<ESRecord> tes4Records)
        {
            if (tes4Records.Count == 0) { return null; }
            TES5BasicType[] tes5Types = tes4Records.Select(r =>
            {
                TES5BasicType? basicType = TypeMapper.GetTES5BasicTypeOrNull(r.RecordType);
                return basicType;
            }).Where(type => type != null).ToArray()!;
            if (tes5Types.Length == 0) { return null; }
            TES5BasicType commonBaseType = TES5InheritanceGraphAnalyzer.GetCommonBaseType(tes5Types);
            return commonBaseType;
        }

        private static ITES5Type? GetTypeByRecords(IReadOnlyList<ESRecord> esRecords, string? scriptName)
        {
            TES5BasicType? commonBaseType = GetCommonBaseTES5Type(esRecords);
            if (commonBaseType == null) { return null; }
            return scriptName != null ? TES5TypeFactory.MemberByValue(scriptName, commonBaseType) : commonBaseType;
        }

        private static TES5BasicType? GetActorOrObjectReferenceTypeByRecords(IReadOnlyList<ESRecord> esRecords)
        {
            return esRecords.Count > 0 ?
                (esRecords.All(r => r.RecordType == ESRecordType.NPC_ || r.RecordType == TES4RecordType.CREA || r.RecordType == TES4RecordType.LVLC) ? TES5BasicType.T_ACTOR : TES5BasicType.T_OBJECTREFERENCE) :
                null;
        }

        public ITES5Type? GetTypeByEDIDWithFollow(string edid, bool followName, bool useScriptTypeCache = true)
        {
            string? scriptName;
            ESRecord[] records = TryGetRecordsByEDIDFollowNAMEAndLookUpSCRIIfNeeded(edid, followName, out scriptName);
            if (useScriptTypeCache && scriptName != null) { return GetScriptTypeByScriptNameFromCache(scriptName, out _); }
            return GetTypeByRecords(records, scriptName);
        }

        /*
             * @throws ConversionException
        */
        public TES5BasicType GetScriptTypeByScriptNameFromCache(string scriptName, out bool found)
        {
            TES5BasicType? value;
            if (ScriptTypes.TryGetValue(scriptName, out value)) { found = true; return value; }
            string scriptNameNoPoundSymbols = scriptName.Replace("#", "");
            if (ScriptTypes.TryGetValue(scriptNameNoPoundSymbols, out value)) { found = true; return value; }
            found = false;
            return TES5BasicType.T_OBJECTREFERENCE;
        }

        private ESRecord? TryGetRecordByEDIDAndFollowNAME(string edid, bool followName, bool throwException)
        {
            ESRecord? record = TryGetRecordByEDIDInTES4Collection(edid);
            if (record == null)
            {
                if (throwException)
                {
                    throw new ConversionException("Cannot resolve script type by searching its base form edid - no record found, " + edid);
                }
                return null;
            }
            ESRecordType recordType = record.RecordType;
            if (followName && (recordType == ESRecordType.REFR || recordType == TES4RecordType.ACRE || recordType == ESRecordType.ACHR))
            {
                //Resolve the reference
                int baseFormid = record.GetSubrecordAsFormID("NAME");
                record = GetRecordByFormID(baseFormid);
            }
            return record;
        }
        public ESRecord GetRecordByEDIDAndFollowNAME(string edid)
        {
            return TryGetRecordByEDIDAndFollowNAME(edid, true, true)!;
        }
        public ESRecord? TryGetRecordByEDIDAndFollowNAME(string edid, bool followName)
        {
            return TryGetRecordByEDIDAndFollowNAME(edid, followName, false);
        }

        private ESRecord[] TryGetRecordsByEDIDFollowNAMEAndLookUpSCRIIfNeeded(string edid, bool followName, out string? scriptEDID)
        {
            scriptEDID = null;
            ESRecord? record = TryGetRecordByEDIDAndFollowNAME(edid, followName);
            if (record == null)
            {
                return Array.Empty<ESRecord>();
            }
            ESRecordType recordType = record.RecordType;
            if (recordType == TES4RecordType.SCPT)
            {
                //Resolve the reference
                ESRecord[] recordsBySCRI = GetRecordsBySCRI(record.FormID);
                if (recordsBySCRI.Length > 0)
                {
                    return recordsBySCRI;
                }
            }
            else
            {
                Nullable<int> scri = record.TryGetSubrecordAsFormID("SCRI");
                if (scri != null)
                {
                    scriptEDID = GetEDIDByFormID(scri.Value);
                }
            }
            return new ESRecord[] { record };
        }

        /*
        * @todo REFACTOR, it's really ugly!
        * @throws ConversionException
        */
        public ITES5Type GetScriptTypeByEDID(string edid)
        {
            ITES5Type? value;
            if (this.edidLowerCache.TryGetValue(edid, out value)) { return value; }
            ESRecord attachedNameRecord = GetRecordByEDIDAndFollowNAME(edid);

            Nullable<int> scriptFormid = attachedNameRecord.TryGetSubrecordAsFormID("SCRI");
            if (scriptFormid == null)
            {
                throw new ConversionException("Cannot resolve script type for " + edid + " - Asked base record has no script bound.");
            }

            string scriptRecordEDID = GetEDIDByFormID(scriptFormid.Value);
            TES5ScriptHeader scriptHeader = scriptHeaderFactory.GetFromCacheOrConstructByBasicType(scriptRecordEDID, TypeMapper.GetTES5BasicType(attachedNameRecord.RecordType), TES5TypeFactory.TES4Prefix, false);
            this.edidLowerCache.Add(edid, scriptHeader.ScriptType);
            return scriptHeader.ScriptType;
        }

        public IEnumerable<KeyValuePair<string, KeyValuePair<int, TES5BasicType>>> GetTypesFromSCROEnumerable(ESRecord scriptTES4Record, StageIndexAndLogIndex? stageIndexAndLogIndex)
        {
            SubrecordData[] scroRecords = scriptTES4Record.GetSCRORecords(stageIndexAndLogIndex).ToArray();
            HashSet<int> foundFormIDs = new HashSet<int>();
            return scroRecords
                .Select(r => r.FirstFourBytesToInt())
                .Where(formID => !foundFormIDs.Contains(formID))
                .Select(formID =>
                {
                    foundFormIDs.Add(formID);
                    string edid;
                    TES5BasicType tes5Type;
                    if (formID == TES5PlayerReference.FormID)
                    {
                        edid = TES5PlayerReference.PlayerRefName;
                        tes5Type = TES5PlayerReference.TES5TypeStatic;
                    }
                    else
                    {
                        ESRecord record = GetRecordByFormID(formID);
                        edid = record.GetSubrecord("EDID").ToStringTrim();
                        /*
                        if (record.RecordType == TES4RecordType.CREA || record.RecordType == TES4RecordType.NPC_)
                        {
                            //These probably just need to be ActorBase, but that doesn't work in all situations.
                            List<int>? formIDsFromName = TryGetFormIDsByName(formID);
                            if (formIDsFromName == null || formIDsFromName.Count != 1)
                            {//If no form IDs were found or if not exactly one form ID was found, refer to the ActorBase.
                                tes5Type = TES5BasicType.T_ACTORBASE;
                            }
                            else
                            {//If exactly one form ID was found, refer to the Actor;
                                if (formIDsFromName != null) { formIDs = formIDsFromName; }
                                tes5Type = TES5BasicType.T_ACTOR;
                            }
                            tes5Type = TES5BasicType.T_ACTORBASE;
                        }
                        else
                        {
                            tes5Type = TypeMapper.GetTES5BasicType(record.RecordType, out _);
                        }
                        */
                        TES5BasicType? tes5TypeNullable = TypeMapper.GetTES5BasicTypeOrNull(record.RecordType);
                        if (tes5TypeNullable == null)
                        {
                            tes5TypeNullable =
                                record.RecordType == TES4RecordType.BSGN && edid == "BirthSignApprentice" ? TES5BasicType.T_OBJECTREFERENCE :
                                record.RecordType == TES4RecordType.SCPT && edid == "Timer" ? TES5BasicType.T_INT :
                                throw new ConversionException(record.RecordType.Name + " could not be converted to Skyrim.");
                        }
                        tes5Type = tes5TypeNullable;
                        //It seems Oblivion.esm's scroll BOOK records are now SCRL records in Skyblivion.esm with the same form ID.
                        if (tes5Type == TES5BasicType.T_BOOK && edid.Contains("scroll", StringComparison.OrdinalIgnoreCase) &&
                            !(edid == "MG05FingersScroll" || edid == "TG11ElderScroll" || edid == "TG04ElderScrollsHistory")/*These actually are BOOKs.*/)
                        {
                            tes5Type = TES5BasicType.T_SCROLL;
                        }
                    }
                    return new KeyValuePair<string, KeyValuePair<int, TES5BasicType>>(edid, new KeyValuePair<int, TES5BasicType>(formID, tes5Type));
                });
        }

        public Dictionary<string, KeyValuePair<int, TES5BasicType>> GetTypesFromSCRO(ESRecord scriptTES4Record, StageIndexAndLogIndex? stageIndexAndLogIndex)
        {
            return GetTypesFromSCROEnumerable(scriptTES4Record, stageIndexAndLogIndex).ToDictionary(kvp => kvp.Key, kvp => kvp.Value,
                    StringComparer.OrdinalIgnoreCase//WTM:  Note:  required since cases aren't consistent (e.g., MS40HalLiurzCourtyardMark vs. MS40HalliurzCourtyardMark--notice second L)
                    );
        }

        public Dictionary<string, KeyValuePair<int, TES5BasicType>> GetTypesFromSCRO(int scriptTES4FormID, StageIndexAndLogIndex? stageIndexAndLogIndex)
        {
            ESRecord scriptTES4Record = GetRecordByFormID(scriptTES4FormID);
            return GetTypesFromSCRO(scriptTES4Record, stageIndexAndLogIndex);
        }

        private Nullable<KeyValuePair<int, TES5BasicType>> GetTypeFromSCRO(ESRecord scriptTES4Record, StageIndexAndLogIndex? stageIndexAndLogIndex, string propertyName, bool throwException)
        {
            var types = GetTypesFromSCRO(scriptTES4Record, stageIndexAndLogIndex);
            KeyValuePair<int, TES5BasicType> type;
            if (types.TryGetValue(propertyName, out type))
            {
                return type;
            }
            if (throwException)
            {
                throw new ConversionException("Form " + scriptTES4Record.TryGetEditorID() + " (" + scriptTES4Record.FormID.ToString() + ")" + (stageIndexAndLogIndex != null ? ", " + stageIndexAndLogIndex.ToString() : "") + " did not have a property named " + propertyName + ".");
            }
            return null;
        }
        public Nullable<KeyValuePair<int, TES5BasicType>> GetTypeFromSCRO(string scriptEDID, string propertyName)
        {
            ESRecord scriptTES4Record = GetRecordByEDIDInTES4Collection(scriptEDID);
            return GetTypeFromSCRO(scriptTES4Record, null, propertyName, !(scriptTES4Record.FormID == 211721 && propertyName == "test"));//WTM:  Note:  Special Case:  property not found in SCRO records
        }
        public Nullable<KeyValuePair<int, TES5BasicType>> GetTypeFromSCRO(int scriptTES4FormID, StageIndexAndLogIndex? stageIndexAndLogIndex, string propertyName)
        {
            ESRecord scriptTES4Record = GetRecordByFormID(scriptTES4FormID);
            return GetTypeFromSCRO(scriptTES4Record, stageIndexAndLogIndex, propertyName, !(scriptTES4FormID == 73629 && stageIndexAndLogIndex != null && stageIndexAndLogIndex.StageIndex == 150 && stageIndexAndLogIndex.LogIndex == 0 && propertyName == "SE02FIN"));//WTM:  Note:  Special Case:  property not found in SCRO records
        }

        public static IEnumerable<string> GetReferenceAliases(ESRecord qust)
        {
            IEnumerable<SubrecordData> qstas = qust.GetSubrecords("QSTA");
            return qstas.Select(qsta => qust.ExpandBytesIntoFormID(qsta)).Distinct().Select(formID => "Alias_" + formID.ToString("X8"));
        }

        public void Dispose()
        {
            esmLazy = null;
            GC.Collect();
        }
    }
}