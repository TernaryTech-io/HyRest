using HyRest.Utilities;
using System.Globalization;
using Ternary.Data.Conversion.Providers;

namespace HyRest.OnBase.Core;

/// <summary>A keyword type: the name, data type, mask and length rules of a keyword.</summary>
public sealed class KeywordType : OnBaseItemTypeService<OnBaseCore, KeywordTypeModel>
{
    private CurrencyFormat? _currencyFormat { get; set; }
    internal CultureInfo Culture => new CultureInfo(Module.App.ClientOptions.DefaultLanguage);
    /// <summary>Wraps a keyword type OnBase returned.</summary>
    public KeywordType(OnBaseCore core, KeywordTypeModel keywordType) : base(core, keywordType)
    {
        
    }
    /// <inheritdoc />
    public override string? Name
    {
        get
        {
            if (Item.Name == null)
                PopulateDetails();
            return Item.Name;
        }
    }
    /// <inheritdoc />
    public override string? SystemName
    {
        get
        {
            if (Item.SystemName == null)
                PopulateDetails();
            return Item.SystemName;
        }
    }
    /// <summary>The data type.</summary>
    [HyRestConverter<DataTypeToStringConverter>]
    public KeywordDataType DataType => KeywordDataType.Get(Item.DataType);
    /// <summary>Whether the keyword type can be searched on.</summary>
    public bool UsedForRetrieval => Item.UsedForRetrieval;
    /// <summary>Whether the keyword type is hidden from users.</summary>
    public bool Invisible => Item.Invisible;
    /// <summary>Length, case and storage settings for text keywords.</summary>
    public AlphanumericSettings? AlphanumericSettings => Item.AlphanumericSettings;
    /// <summary>The currency format id, for currency keywords.</summary>
    public string? CurrencyFormatId => Item.CurrencyFormatId;
    /// <summary>The currency format, fetched on first use.</summary>
    public CurrencyFormat? CurrencyFormat
    {
        get
        {
            if (_currencyFormat == null && Item.CurrencyFormatId != null)
                _currencyFormat = Module.CurrencyFormats[Item.CurrencyFormatId];
            return _currencyFormat;
        }
    }
    /// <summary>Whether values are masked for users without the right to see them.</summary>
    public bool IsSecurityMasked => Item.IsSecurityMasked;
    /// <summary>The input mask, if any.</summary>
    public KeywordTypeMaskSettings? MaskSettings => Item.MaskSettings;
    /// <summary>A converter that checks and formats values for this keyword type.</summary>
    public IDataTypeConversionProvider CreateKeywordDataTypeHandler()
        => DataType.GetProvider(this);
    /// <inheritdoc />
    public override string? ToJson()
        => JsonUtility.Serialize(this);

    private void PopulateDetails()
    {
        var keyType = Module.KeywordTypes[Item.Id];
        if (keyType != null)
            ReplaceModel(keyType.Item);
    }
}
    
