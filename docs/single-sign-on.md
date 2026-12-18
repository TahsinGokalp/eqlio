# Single sign-on

Users can sign in with their organisation account through an OpenID Connect identity provider, such as Keycloak, Microsoft Entra ID or Google. Local accounts with a password keep working next to it, and password sign-in can be turned off once the provider is in use.

A SAML 2.0 identity provider can be set up next to it, with the same account rules ([saml.md](saml.md)), and so can an LDAP directory such as Active Directory, where users sign in with their directory user name and password ([ldap.md](ldap.md)).

## How it works

- An owner sets up one provider under **Settings → Single sign-on**. The sign-in page then shows **Sign in with your organisation account**.
- Eqlio uses the authorization code flow with PKCE (`S256`). The state, the nonce and the PKCE verifier of a sign-in are kept in an encrypted, HTTP-only cookie of that browser for ten minutes, so the provider's answer is only accepted by the browser that started the sign-in.
- The code is redeemed at the provider's token endpoint from the server, with the client secret. The ID token is checked: its signature against the provider's published keys, the issuer, the audience (and `azp` when there are several audiences), its lifetime and the nonce.
- A user is identified by the provider's issuer and the user's subject (`sub`). After the first sign-in the Eqlio account stays linked to them, even if the e-mail address changes at the provider.
- The client secret is encrypted with the secrets key ring (the `keys` volume), like the AI provider keys and the mail password. The API never sends it back; the settings only say whether one is stored.
- When the sign-in does not work, the sign-in page says why: the sign-in was cancelled or took too long, the provider failed, the address is not verified, there is no account, the domain is not allowed, the account is disabled. The details of a provider failure are written to the API's log.

## Linking and creating accounts

The first time someone signs in through the provider, Eqlio looks for an account with the e-mail address the provider sent.

- **An account with that address exists** (also an open invitation): it is linked to the provider's user, and an open invitation counts as accepted. This happens **only when the provider says the address is verified**: the `email_verified` claim, or Microsoft Entra ID's `xms_edov`. An address the provider has not verified could have been typed in by anyone, and linking on it would hand them someone else's account.
- **No account has that address**: what happens is chosen under **First sign-in**:
  - *Only users who already have an account or an invitation* (the default): the sign-in is refused. Invite people under **Settings → Users**; they then accept by signing in through the provider with the invited address.
  - *Create an account for anyone the provider signs in.*
  - *Create an account only for addresses of the listed domains.* Subdomains must be listed on their own.

  A new account is made only for a verified address too. It has no password and the role **viewer**, unless role mapping gives it another.
- An account that is already linked to another user of the same provider is not linked again; a disabled account cannot sign in through the provider either.

## Role mapping

Role mapping is optional. Name the claim that carries the user's groups or roles (for example `groups` or `roles`; a dotted path such as `realm_access.roles` reads a nested value), and map its values to the roles viewer, member and admin.

- With at least one mapping, the provider decides the role **at every sign-in**: the highest role any of the user's values maps to, and viewer when none matches. A user taken out of a group loses the role at the next sign-in.
- Owners are never changed by the provider, and no value maps to owner: that role is given in Eqlio only (see [roles.md](roles.md)).
- When the ID token does not carry the claim (or the e-mail address), Eqlio reads them from the provider's user info endpoint.
- A team can name one value of the same claim: holders join the team at every sign-in with the role the team gives, and leave it when they no longer hold the value ([teams.md](teams.md#single-sign-on-groups)).
- Role changes made this way, accounts created and accounts linked are written to the audit log ([audit-log.md](audit-log.md)).

Only owners can see and change the single sign-on settings, because role mapping can make administrators and password sign-in can be turned off.

## Turning off password sign-in

**Password sign-in → Turn off sign-in with e-mail address and password** stops all sign-ins with a password, the change of passwords and accepting invitations with a password. First-run setup is not affected.

To keep an owner from locking everyone out, it can only be turned off by an owner whose own account is linked to the provider: sign in through the provider once first. Removing the provider turns password sign-in back on.

### Locked out

If the provider stops working while password sign-in is off, an owner turns it back on on the server. In the Compose installation:

```sh
docker compose exec api dotnet Eqlio.Api.dll enable-local-sign-in
```

An owner whose account was made through the provider has no password. Give it one with:

```sh
docker compose exec api dotnet Eqlio.Api.dll reset-password owner@example.org
```

The command prints a new random password once; sign in with it and change it in the account menu. It also ends that user's other sessions. Both commands are written to the audit log ([audit-log.md](audit-log.md)); `enable-local-sign-in` also turns password sign-in back on when the SAML or LDAP settings turned it off ([saml.md](saml.md), [ldap.md](ldap.md)). When the API container is not running, use `docker compose run --rm api enable-local-sign-in` instead. In a development checkout, run `dotnet run --project src/Eqlio.Api -- enable-local-sign-in`.

Whoever can run commands in the API container can read the database anyway, so the commands ask for nothing more.

## Setting up

1. Open **Settings → Single sign-on** and copy the **redirect URI**, for example `https://eqlio.example.org/api/auth/sso/callback`. Set `EQLIO_PUBLIC_URL` ([install.md](install.md#settings)) behind a reverse proxy, so the address is the one people use.
2. Register Eqlio at the provider as a web application (a confidential client) with that redirect URI. Note the client ID and the client secret.
3. Enter the provider's issuer or discovery address, the client ID and the secret. The scopes `openid profile email` are the default; `email` is needed to link and create accounts.
4. Choose what happens at a first sign-in, and the role mapping if you want it.
5. Tick **Offer sign-in with the organisation account**, save, and press **Check provider**.
6. Sign in through the provider in a private window. Turn off password sign-in only after that works.

The API must reach the provider's discovery document, keys and token endpoint: through the [outgoing proxy](install.md#outgoing-proxy) when one is set, or on the internal network for a provider hosted there. Providers must use HTTPS; for a provider on a trusted local network without it, set `SingleSignOn__RequireHttps: "false"` for the API in `compose.override.yml`.

### Keycloak

1. In the realm, **Clients → Create client**: type *OpenID Connect*, client ID `eqlio`. Turn on **Client authentication** and keep only **Standard flow**.
2. **Valid redirect URIs**: Eqlio's redirect URI. Under **Advanced → Proof Key for Code Exchange Code Challenge Method** choose `S256`.
3. **Credentials**: copy the client secret.
4. For role mapping by group: in the client's **Client scopes** tab open **eqlio-dedicated → Configure a new mapper → Group Membership**, token claim name `groups`, **Full group path** off, **Add to ID token** on. Map group names such as `eqlio-admins` in Eqlio, with the claim `groups`. For realm roles use the claim `realm_access.roles`, with **Add to ID token** on for the realm roles mapper.
5. In Eqlio: issuer `https://keycloak.example.org/realms/<realm>`.

Users' addresses must be marked **Email verified** in Keycloak, by the user confirming them or by an administrator; otherwise Eqlio refuses to link or create an account.

### Microsoft Entra ID

1. **App registrations → New registration**, supported account types *Accounts in this organizational directory only*. Redirect URI: platform *Web*, Eqlio's redirect URI.
2. **Certificates & secrets → New client secret**: copy the value (not the ID). Entra secrets expire; note the date.
3. **Token configuration → Add optional claim → ID**: `email` and `xms_edov`. Entra does not send `email_verified`; `xms_edov` says the domain of the address is verified by its owner, and Eqlio accepts it instead.
4. For role mapping: **Token configuration → Add groups claim** (security groups, *Group ID* in the ID token), and map the groups' object IDs with the claim `groups`. Or define **App roles** and map their values with the claim `roles`.
5. In Eqlio: issuer `https://login.microsoftonline.com/<tenant ID>/v2.0`, the application (client) ID and the secret.

Use the tenant's own address, not `common` or `organizations`: their tokens name each user's own tenant as the issuer, which Eqlio does not accept.

### Google

1. In the Google Cloud console, **Google Auth Platform → Clients → Create client**, type *Web application*, with Eqlio's redirect URI under **Authorized redirect URIs**. Copy the client ID and secret.
2. In Eqlio: issuer `https://accounts.google.com`.
3. Google sends no groups, so leave role mapping empty and give roles in Eqlio. For a Google Workspace organisation, choose *Create an account only for addresses of the listed domains* with the organisation's domain, or invite users.

## Settings of the API

| Setting | Meaning | Default |
|---|---|---|
| `SingleSignOn__RequireHttps` | The provider's addresses must use HTTPS | `true` |
| `SingleSignOn__FlowLifetime` | How long a sign-in may take at the provider | `00:10:00` |

## Not supported yet

- More than one OpenID Connect provider at a time (one SAML 2.0 identity provider can be added next to it, see [saml.md](saml.md)).
- Signing out at the provider (RP-initiated or back-channel logout): signing out of Eqlio ends the Eqlio session only.
- Unlinking an account from the provider in the interface; delete and invite the user again instead.
