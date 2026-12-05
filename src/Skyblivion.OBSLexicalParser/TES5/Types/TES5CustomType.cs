using Skyblivion.OBSLexicalParser.Utilities;
using System;
using System.Collections.Generic;

namespace Skyblivion.OBSLexicalParser.TES5.Types
{
    class TES5CustomType : ITES5Type, IEquatable<ITES5Type>
    {
        private readonly string prefix;
        public TES5BasicType NativeType { get; set; }
        private static readonly EquatableUtility<TES5CustomType, ITES5Type> equatableUtility = new EquatableUtility<TES5CustomType, ITES5Type>((left, right) =>
          {
              if (left.Value == right.Value && left.NativeType == right.NativeType)
              {
                  TES5CustomType? rightCustomType = right as TES5CustomType;
                  return rightCustomType is null || left.prefix == rightCustomType.prefix;
              }
              return false;
          });

        public TES5CustomType(string originalName, string prefix, TES5BasicType nativeType, bool allowNativeTypeInference)
        {
            this.Value = NameTransformer.Limit(originalName, prefix);
            this.prefix = prefix;
            this.OriginalName = originalName;
            this.NativeType = nativeType;
            this.AllowNativeTypeInference = allowNativeTypeInference;
            //qt = new ReflectionClass(get_class(this));//WTM:  Change:  Unused
            //this.constants = qt.getConstants();
        }

        private static bool Equals(TES5CustomType left, ITES5Type? right)
        {
            return equatableUtility.Equals(left, right);
        }
        public bool Equals(ITES5Type? other)
        {
            return Equals(this, other);
        }
        public override bool Equals(object? obj)
        {
            return equatableUtility.Equals(this, obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(NativeType, prefix, Value);
        }

        public string Value { get; }

        public string OutputSingle => this.prefix + this.Value;

        public IEnumerable<string> Output => [OutputSingle];

        public bool IsPrimitive => this.NativeType.IsPrimitive;

        public bool IsNativePapyrusType => false;

        public bool AllowInference => false;

        public bool AllowNativeTypeInference { get; }

        public string OriginalName { get; }
    }
}