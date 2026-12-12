using System.Globalization;

namespace HyRest.OnBase.Administration;

/// <summary>An OnBase password policy: the rules a password must meet.</summary>
public sealed class PasswordPolicy : AdministrationItem<PasswordPolicyModel>
{
    internal PasswordPolicy(OnBaseAdministration module, PasswordPolicyModel model, bool detailed) : base(module, model, detailed)
    {
    }

    /// <summary>The policy's description.</summary>
    /// <remarks>Policy lists include this, so it never fetches the full configuration.</remarks>
    public string? Description => Item.Description;

    /// <summary>Whether this is the system's default policy.</summary>
    /// <remarks>Policy lists include this, so it never fetches the full configuration.</remarks>
    public bool IsDefault => Item.DefaultPasswordPolicy;

    /// <summary>The policy's place in the list of policies.</summary>
    public double SequenceNumber => Item.SequenceNumber;

    /// <summary>The kind of policy.</summary>
    public PasswordPolicyPolicyType PolicyType => Detailed(m => m.PolicyType);

    /// <summary>Whether the policy is locked.</summary>
    public bool IsLocked => Detailed(m => m.IsLocked);

    /// <summary>The rules a password must meet.</summary>
    public IReadOnlyList<PasswordPolicyRule> Rules => Detailed(m => (IReadOnlyList<PasswordPolicyRule>?)m.PolicyRules?.ToList() ?? []);

    /// <inheritdoc />
    private protected override Task<PasswordPolicyModel?> FetchAsync(CancellationToken token)
        => Service.GetPasswordPolicy(Item.Id, token);

    /// <summary>Changes the policy: <paramref name="change"/> edits a copy of the configuration, which is then sent to OnBase.</summary>
    /// <param name="change">Edits the configuration.</param>
    /// <param name="token">Cancels the request.</param>
    public Task UpdateAsync(Action<PasswordPolicyModel> change, CancellationToken token = default)
        => UpdateWithAsync(change, (m, hash, ct) => Service.UpdatePasswordPolicy(Item.Id, m, hash, ct), token);

    /// <inheritdoc cref="UpdateAsync"/>
    public void Update(Action<PasswordPolicyModel> change) => Sync(ct => UpdateAsync(change, ct));

    /// <summary>Makes this the system's default password policy.</summary>
    /// <param name="token">Cancels the request.</param>
    public async Task MakeDefaultAsync(CancellationToken token = default)
    {
        var number = int.Parse(Item.Id, NumberStyles.Integer, CultureInfo.InvariantCulture);
        if (!await Service.SetDefaultPasswordPolicy(number, token).ConfigureAwait(false))
            throw Gone();
        Module.PasswordPolicies.Reset();
    }

    /// <inheritdoc cref="MakeDefaultAsync"/>
    public void MakeDefault() => Sync(MakeDefaultAsync);
}
