using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Accounts.Ldap;

/// <summary>The parts of the directory client that need no server: escaping, filters, DNs and the refusals made before connecting.</summary>
public sealed class LdapDirectoryTests
{
    [Theory]
    [InlineData("ada", "ada")]
    [InlineData("*", "\\2a")]
    [InlineData("ada)(uid=*", "ada\\29\\28uid=\\2a")]
    [InlineData("*)(|(objectClass=*", "\\2a\\29\\28|\\28objectClass=\\2a")]
    [InlineData("back\\slash", "back\\5cslash")]
    [InlineData("nul\0", "nul\\00")]
    [InlineData("şükrü", "şükrü")]
    public void Filter_values_are_escaped(string value, string escaped) =>
        Assert.Equal(escaped, LdapDirectory.EscapeFilterValue(value));

    [Fact]
    public void Placeholders_are_filled_in_escaped()
    {
        Assert.Equal("(&(objectClass=user)(sAMAccountName=a\\2a))", LdapDirectory.Filter("(&(objectClass=user)(sAMAccountName={username}))", "a*"));
        Assert.Equal(
            "(&(objectClass=groupOfNames)(member=cn=Sam \\28Ops\\29,dc=example,dc=org))",
            LdapDirectory.Filter("(&(objectClass=groupOfNames)(member={dn}))", "sam", "cn=Sam (Ops),dc=example,dc=org"));
    }

    [Theory]
    [InlineData("CN=Eqlio Admins,OU=Groups,DC=example,DC=org", "Eqlio Admins")]
    [InlineData("cn=Smith\\, John,ou=people,dc=example,dc=org", "Smith, John")]
    [InlineData("cn=a\\2cb,dc=x", "a,b")]
    [InlineData("cn=admins+uid=1,dc=x", "admins")]
    [InlineData("not a dn", null)]
    public void The_first_rdn_value_is_the_groups_name(string dn, string? name) =>
        Assert.Equal(name, LdapDirectory.FirstRdnValue(dn));

    [Theory]
    [InlineData("(uid={username})", true)]
    [InlineData("(&(objectClass=user)(sAMAccountName={username})(!(userAccountControl:1.2.840.113556.1.4.803:=2)))", true)]
    [InlineData("(cn=a\\29b)", true)]
    [InlineData("uid={username}", false)]
    [InlineData("(uid={username}))(|(uid=*)", false)]
    [InlineData("((uid={username})", false)]
    [InlineData("(uid={username})(x=y)", false)]
    public void Filters_must_be_one_balanced_expression(string filter, bool valid) =>
        Assert.Equal(valid, LdapSettingsRequest.IsFilter(filter));

    [Theory]
    [InlineData("mail", true)]
    [InlineData("sAMAccountName", true)]
    [InlineData("userCertificate;binary", true)]
    [InlineData("0.9.2342.19200300.100.1.3", true)]
    [InlineData("mail)(x", false)]
    [InlineData("1mail", false)]
    [InlineData("", false)]
    public void Attribute_names_are_checked(string name, bool valid) =>
        Assert.Equal(valid, LdapSettingsRequest.IsAttributeName(name));

    [Theory]
    [InlineData("ada", "")]
    [InlineData("", "secret")]
    [InlineData("   ", "secret")]
    [InlineData("ada\n", "secret")]
    public async Task Empty_passwords_and_user_names_are_refused_without_connecting(string userName, string password)
    {
        // Nothing listens on port 1: a connection attempt would end as a directory error, not as wrong credentials.
        var settings = new LdapConnectionSettings(
            "127.0.0.1", 1, LdapSecurity.None, true, null, "cn=eqlio,dc=example,dc=org", "service", "dc=example,dc=org",
            "(uid={username})", "mail", null, LdapGroupSource.None, "memberOf", null, "(member={dn})");
        var failure = await Assert.ThrowsAsync<LdapDirectoryException>(() =>
            new LdapDirectory(NullLogger<LdapDirectory>.Instance).AuthenticateAsync(settings, userName, password, CancellationToken.None));
        Assert.Equal(LdapFailure.InvalidCredentials, failure.Failure);
    }

    [Fact]
    public async Task An_unreachable_directory_is_a_directory_failure()
    {
        var settings = new LdapConnectionSettings(
            "127.0.0.1", 1, LdapSecurity.None, true, null, "cn=eqlio,dc=example,dc=org", "service", "dc=example,dc=org",
            "(uid={username})", "mail", null, LdapGroupSource.None, "memberOf", null, "(member={dn})");
        var failure = await Assert.ThrowsAsync<LdapDirectoryException>(() =>
            new LdapDirectory(NullLogger<LdapDirectory>.Instance).AuthenticateAsync(settings, "ada", "secret", CancellationToken.None));
        Assert.Equal(LdapFailure.Directory, failure.Failure);
        Assert.DoesNotContain("secret", failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("service", settings.ToString(), StringComparison.Ordinal);
    }
}
