namespace HyRest.OnBase.Administration;

/// <summary>The OnBase password policies, fetched on first use.</summary>
public sealed class PasswordPolicies : AdministrationCollection<PasswordPolicy, PasswordPolicyModel>
{
    internal PasswordPolicies(OnBaseAdministration module) : base(module)
    {
    }

    /// <summary>The system's default password policy, if OnBase marks one.</summary>
    public PasswordPolicy? Default => FirstOrDefault(p => p.IsDefault);

    /// <inheritdoc />
    private protected override async Task<IEnumerable<PasswordPolicyModel>?> ListAsync(CancellationToken token)
        => (await Service.GetPasswordPolicies(token).ConfigureAwait(false))?.Items;

    /// <inheritdoc />
    private protected override Task<PasswordPolicyModel?> GetAsync(string id, CancellationToken token)
        => Service.GetPasswordPolicy(id, token);

    /// <inheritdoc />
    private protected override PasswordPolicy Wrap(PasswordPolicyModel model, bool detailed) => new(Module, model, detailed);

    /// <summary>Creates a password policy.</summary>
    /// <param name="name">The policy name.</param>
    /// <param name="rules">The rules a password must meet.</param>
    /// <param name="configure">Sets other options, such as the description or policy type.</param>
    /// <param name="token">Cancels the request.</param>
    /// <returns>The new policy.</returns>
    public async Task<PasswordPolicy> CreateAsync(string name, IEnumerable<PasswordPolicyRule>? rules = null, Action<PasswordPolicyModel>? configure = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var model = new PasswordPolicyModel { Name = name, PolicyRules = rules?.ToList() };
        configure?.Invoke(model);
        return Created(await Service.CreatePasswordPolicy(model, token).ConfigureAwait(false));
    }

    /// <inheritdoc cref="CreateAsync"/>
    public PasswordPolicy Create(string name, IEnumerable<PasswordPolicyRule>? rules = null, Action<PasswordPolicyModel>? configure = null)
        => Sync(ct => CreateAsync(name, rules, configure, ct));
}
