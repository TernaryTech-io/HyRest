namespace HyRest.OnBase.Administration;

public class User : OnBaseItemTypeService<OnBaseAdministration, UserModel>
{
    internal User(OnBaseAdministration module, UserModel user) : base(module, user)
    {

    }
    /// <inheritdoc />
    public override string? Name
    {
        get
        {
            if (Item.Name == null)
                Sync(_ => GetDetailedModel());
            return Item.Name;
        }
    }
    public string? RealName
    {
        get
        {
            if (Item.RealName == null)
                Sync(_ => GetDetailedModel());
            return Item.RealName;
        }
    }
    public string? EmailAddress
    {
        get
        {
            if (Item.EmailAddress == null)
                Sync(_ => GetDetailedModel());
            return Item.EmailAddress;
        }
    }
    public bool Active => !Item.Deactivated;

    private async Task GetDetailedModel()
    {
        var userModel = await Module.Service.GetUser(Item.Id);
        if (userModel is not null)
            ReplaceModel(userModel);
    }
}