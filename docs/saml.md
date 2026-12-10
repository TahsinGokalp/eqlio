# SAML 2.0 sign-in

Users can sign in through a SAML 2.0 identity provider, such as Keycloak, Microsoft Entra ID, AD FS, Shibboleth or SimpleSAMLphp. Eqlio is the service provider. The SAML provider can be turned on next to the OpenID Connect provider ([single-sign-on.md](single-sign-on.md)): the sign-in page then shows a button for each, and the rules for linking and creating accounts, role mapping and teams are the same.

## How it works

- An owner sets up one SAML identity provider under **Settings → Single sign-on → SAML 2.0 identity provider**, from the provider's metadata: read from its address, or uploaded as a file. The sign-in page then shows **Sign in with your organisation account** (with **(SAML)** after it when the OpenID Connect provider is offered too).
- Eqlio sends the authentication request with the HTTP-Redirect binding and takes the response with the HTTP-POST binding at the assertion consumer service. Requests are not signed; Eqlio has no key of its own, so encrypted assertions are not supported either.
- Only responses to a request this browser started are taken. The request's ID, Eqlio's entity ID and the address responses are posted to travel in an encrypted, HTTP-only cookie of that browser for ten minutes. The identity provider posts the response from its own site, so over HTTPS the cookie is `SameSite=None; Secure`. Responses the identity provider sends without a request (IdP-initiated sign-in) are refused.
- Each response is checked before anyone is signed in:
  - **Signature.** The response, the assertion or both must be signed with RSA-SHA256, RSA-SHA384 or RSA-SHA512 by one of the signing certificates in the stored metadata; any other certificate, a missing signature or an invalid one is refused. The response must carry exactly one assertion directly, and the signature must cover the element that is read, so a signed assertion moved elsewhere in the document (XML signature wrapping) is refused. Documents with a DTD are refused.
  - **Issuer.** The response, when it names one, and the assertion must name the provider's entity ID from the metadata.
  - **Audience.** The assertion must be restricted to Eqlio's entity ID.
  - **Recipient and destination.** A bearer subject confirmation must name Eqlio's assertion consumer service address, and the response's destination, when given, must be that address.
  - **Request.** The response, and the subject confirmation when it names one, must answer the request this browser started.
  - **Time.** The assertion's conditions and its subject confirmation must not have expired or not have started yet; three minutes of clock difference are allowed.
  - **Replay.** The ID of every accepted assertion is kept in the database until it expires, so the same assertion signs in only once, also with several copies of the API.
- A user is identified by the provider's entity ID and the user's name ID. The name ID must not be transient, since a transient one changes at every sign-in; use persistent, e-mail or unspecified.
- When the sign-in does not work, the sign-in page says so, and the reason is written to the API's log and the audit log as a failed sign-in (`SAML: provider`, `SAML: replayed`, or the account reason such as `SAML: noAccount`).

## Attributes

| Setting | Meaning | Default |
|---|---|---|
| E-mail address attribute | The attribute with the user's address. A name ID in the e-mail address format is used when it is missing | `email` |
| Name attribute | The user's name; written to the API's log at sign-in only, since Eqlio accounts have no name | none |
| Group or role attribute | The attribute with the user's groups or roles, for role mapping and teams | none |

An attribute matches by its name or its friendly name. A multi-valued attribute gives all its values.

## Linking and creating accounts

The rules are those of [single-sign-on.md](single-sign-on.md#linking-and-creating-accounts): an account already linked to the provider's user signs in; otherwise an account with the same e-mail address is linked, or a new one created when **First sign-in** allows it.

OpenID Connect providers say whether an address is verified; SAML has no standard way to. The setting **The identity provider checks the e-mail addresses it sends** (on by default) is the owner's statement about their provider. Turn it off when users can change their own address at the provider: then an address neither links an existing account nor creates one, and only accounts already linked to the provider sign in (link them by inviting the user while the setting is on, or turn it on for the first sign-ins only).

A user who signs in through both providers with the same verified address gets the same account, linked to each provider separately.

## Role mapping and teams

As for OpenID Connect ([single-sign-on.md](single-sign-on.md#role-mapping)): with at least one mapping, the values of the group or role attribute decide the role at every sign-in, owners are never changed, and a team's single sign-on group is matched against the same values ([teams.md](teams.md#single-sign-on-groups)). Microsoft Entra ID and AD FS send group object IDs or names in the attribute `http://schemas.microsoft.com/ws/2008/06/identity/claims/groups`.

## Turning off password sign-in

Password sign-in can be turned off from the SAML settings too, under the same rule: only by an owner whose own account is linked to the SAML provider, so sign in through it once first. Password sign-in is off while either provider has it turned off; removing a provider turns its setting off.

If the identity provider stops working while password sign-in is off, an owner turns it back on on the server, as described in [single-sign-on.md](single-sign-on.md#locked-out):

```sh
docker compose exec api dotnet Eqlio.Api.dll enable-local-sign-in
docker compose exec api dotnet Eqlio.Api.dll reset-password owner@example.org
```

`enable-local-sign-in` turns password sign-in back on for every provider, including the LDAP directory ([ldap.md](ldap.md)).

## Certificate renewal

Eqlio trusts only the signing certificates in the stored metadata; it does not check a certificate chain or revocation, and still accepts a certificate past its end date. The settings page lists the certificates with their end dates and marks expired ones.

To change the identity provider's signing key without an interruption:

1. Add the new certificate to the identity provider's metadata next to the old one, without signing with it yet. Most providers do this when a new key is added (in Keycloak, add a new RSA key provider with a lower priority, or a passive key).
2. Let Eqlio read the metadata again: with a metadata address, press **Read metadata again**, or wait for the daily reading at the next sign-in; with an uploaded file, upload the new metadata. Both certificates are now listed.
3. Switch the identity provider to sign with the new key.
4. Remove the old certificate from the provider, and read or upload the metadata again.

If the provider signs with a new key before Eqlio has its certificate, every sign-in fails with `SAML: provider` and the API logs `Signature is invalid`; read or upload the metadata again. When the metadata at the address names another entity ID, reading it again is refused: save the settings to switch to that provider on purpose, since its users are other users.

## Setting up

1. Open **Settings → Single sign-on** and look under **Eqlio at the identity provider**: the **entity ID** (for example `https://eqlio.example.org/api/auth/saml/metadata`), the **assertion consumer service** address (`…/api/auth/saml/acs`) and the link to Eqlio's metadata. Set `EQLIO_PUBLIC_URL` ([install.md](install.md#settings)) behind a reverse proxy, so the addresses are the ones people use, and keep it: the entity ID is made from it.
2. Register Eqlio at the identity provider with those values, or import Eqlio's metadata there. Responses or assertions must be signed; requests from Eqlio are not, so the provider must not require signed requests.
3. Make the provider send the e-mail address (and the groups, for role mapping) as attributes, and a persistent, e-mail or unspecified name ID.
4. In Eqlio, enter the provider's metadata address or upload its metadata file, the attribute names, the first sign-in rule and the role mapping.
5. Tick **Offer sign-in with the SAML identity provider** and save. The page shows the provider's entity ID, sign-in address and certificates. A warning appears when the metadata asks for signed requests.
6. Sign in through the provider in a private window. Turn off password sign-in only after that works.

The API must reach the metadata address: through the [outgoing proxy](install.md#outgoing-proxy) when one is set, or on the internal network. Browsers must reach the provider's sign-in address. The metadata address and the sign-in address must use HTTPS; for a provider on a trusted local network without it, set `SingleSignOn__RequireHttps: "false"` for the API in `compose.override.yml`. Over plain HTTP the flow cookie cannot be `SameSite=None`, and the sign-in only works when Eqlio and the provider are on the same site.

### Keycloak

1. In the realm, **Clients → Create client**: type *SAML*, client ID Eqlio's entity ID (for example `https://eqlio.example.org/api/auth/saml/metadata`). Or **Clients → Import client** with Eqlio's metadata file.
2. **Valid redirect URIs** and, under **Advanced → Assertion Consumer Service POST Binding URL**, Eqlio's assertion consumer service address.
3. **Settings → Signature and Encryption**: **Sign documents** on (or **Sign assertions** on), algorithm `RSA_SHA256`. **Keys**: **Client signature required** off. Leave encryption off.
4. **Name ID format** `username` (or `persistent`), **Force name ID format** on.
5. **Client scopes → …-dedicated → Add mapper → By configuration**: *User Property*, property `email`, SAML attribute name `email`. For role mapping, *Group list*, attribute name `groups`, **Full group path** off, **Single group attribute** off.
6. In Eqlio: metadata address `https://keycloak.example.org/realms/<realm>/protocol/saml/descriptor`, group or role attribute `groups`.

### SimpleSAMLphp

1. Add Eqlio to `metadata/saml20-sp-remote.php` with its entity ID and assertion consumer service (or convert Eqlio's metadata with the metadata converter), with `'sign.response' => true` or the default signed assertion.
2. Release the e-mail address and groups with an attribute filter, for example `mail` and `eduPersonAffiliation`, and set the name ID format to persistent.
3. In Eqlio: metadata address `https://idp.example.org/simplesaml/module.php/saml/idp/metadata`, e-mail address attribute `mail` (or its `urn:oid:0.9.2342.19200300.100.1.3` name), group attribute as released.

### Microsoft Entra ID

1. **Enterprise applications → New application → Create your own application** (*Integrate any other application you don't find in the gallery*), then **Single sign-on → SAML**.
2. **Basic SAML Configuration**: identifier (entity ID) and reply URL (assertion consumer service) from Eqlio, or **Upload metadata file** with Eqlio's metadata.
3. **Attributes & Claims**: add a claim `email` with source attribute `user.mail`. For role mapping, **Add a group claim**; Entra sends group object IDs in `http://schemas.microsoft.com/ws/2008/06/identity/claims/groups`. The name identifier may stay `user.userprincipalname`.
4. **SAML Certificates**: copy the **App Federation Metadata Url** into Eqlio's metadata address. Entra signs the assertion by default.
5. Assign users or groups to the application.

### AD FS

1. **Relying Party Trusts → Add Relying Party Trust**, claims aware, and import Eqlio's metadata from its address or file.
2. Add claim issuance rules: *Send LDAP Attributes as Claims* with `E-Mail-Addresses` to an outgoing claim named `email`, and `Token-Groups - Unqualified Names` to `http://schemas.microsoft.com/ws/2008/06/identity/claims/groups` for role mapping; and a *Transform an Incoming Claim* rule that makes a persistent name ID.
3. In Eqlio: metadata address `https://adfs.example.org/FederationMetadata/2007-06/FederationMetadata.xml`.

## Settings of the API

The settings of [single-sign-on.md](single-sign-on.md#settings-of-the-api) apply to SAML too: `SingleSignOn__RequireHttps` for the metadata and sign-in addresses, and `SingleSignOn__FlowLifetime` for how long a sign-in may take at the provider.

## Not supported yet

- Signed authentication requests, encrypted assertions and Eqlio's own signing or encryption key.
- Sign-in started at the identity provider (IdP-initiated), single logout and the artifact binding.
- More than one SAML identity provider, or metadata files that describe several identity providers (the first one is used).
- Checking the signature of the identity provider's metadata; it is trusted because the owner chose its address (over HTTPS) or uploaded it.
- Storing the user's name from the name attribute; Eqlio accounts have no name field.
