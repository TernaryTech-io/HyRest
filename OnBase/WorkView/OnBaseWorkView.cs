using HyRest.OnBase.ApiServices;

namespace HyRest.OnBase.WorkView;

/// <summary>The OnBase WorkView API: applications, classes, attributes and filters.</summary>
public sealed partial class OnBaseWorkView : OnBaseModule<OnBaseWorkViewService>, IOnBaseWorkView
{
    internal OnBaseWorkView(OnBaseApp app, OnBaseWorkViewService service) : base(app, service)
    {
        Applications = new Applications(this);
        Classes = new Classes(this);
        Attributes = new Attributes(this);
        Filters = new Filters(this);
    }
    /// <summary>The WorkView applications the user can see.</summary>
    public Applications Applications { get; }
    /// <summary>The WorkView classes, across applications.</summary>
    public Classes Classes { get; }
    /// <summary>The WorkView attributes, across classes.</summary>
    public Attributes Attributes { get; }
    /// <summary>The WorkView filters, across classes.</summary>
    public Filters Filters { get; set; }
}
