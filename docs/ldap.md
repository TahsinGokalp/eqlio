# LDAP and Active Directory sign-in

Users can sign in with the user name and password of an LDAP directory, such as Microsoft Active Directory or OpenLDAP, for organisations without a single sign-on server. The directory can be turned on next to the OpenID Connect and SAML providers ([single-sign-on.md](single-sign-on.md), [saml.md](saml.md)); the rules for linking and creating accounts, role mapping and teams are the same.

## How it works

- An owner sets up one directory under **Settings → Single sign-on → LDAP directory**. While it is turned on, the sign-in page shows **Sign in with your directory account**, which opens a form for the directory user name and password.
- At every sign-in Eqlio opens a new connection to the directory and:
  1. binds as the **service account** and searches the **search base** (with everything below it) with the **user filter**, in which `{username}` stands for what the user typed;
  2. refuses the sign-in unless the filter finds exactly one entry, so a filter that is too wide cannot sign in the wrong person;
  3. binds as that entry with the password the user typed: the directory checks the password, and Eqlio never stores it;
  4. binds as the service account again and reads the user's e-mail address, name and groups.
- Nothing is cached: group memberships, roles and teams are read again at every sign-in, and a user turned off in the directory can no longer sign in.
- A user is identified by the entry's `objectGUID` (Active Directory) or `entryUUID` (OpenLDAP), or by the entry's DN when the directory has neither. Renaming or moving the entry keeps the link.
- Requests to the directory time out after 15 seconds. Referrals are not followed.

## Security

- **Encryption.** The connection uses LDAPS (TLS from the start, usually port 636; the default) or StartTLS (a plain connection switched to TLS before anything is sent, usually port 389). *None* sends the users' and the service account's passwords readable over the network; it has to be chosen on purpose, the settings warn about it, and it is meant only for a directory on the same host or a trusted network segment.
- **Certificate.** The server's certificate must be trusted and valid for the server name, on by default. For a directory whose certificate comes from the organisation's own certificate authority, paste that CA certificate (PEM) under **Trusted CA certificate**; it is trusted for the directory in addition to the system's CAs. Turning the check off is meant for a test only: anyone who can redirect the connection could then pose as the directory and read the passwords.
- **Filter injection.** What the user types is escaped before it goes into the user filter and the group filter (RFC 4515: `*`, `(`, `)`, `\` and NUL are written as `\2a`, `\28`, `\29`, `\5c` and `\00`), and so is the user's DN in the group filter. A user name such as `*` or `admin)(|(uid=*` matches no one. User names longer than 256 characters or with control characters are refused without asking the directory.
- **Empty passwords.** A bind with a DN and no password is an "unauthenticated" bind that many directories accept without checking anything (RFC 4513, section 5.1.2). Eqlio refuses an empty password before anything is sent, and never binds the service account without its password.
- **Service account password.** It is stored encrypted with the key ring Eqlio keeps for stored secrets, never sent back by the API (the settings only say whether one is stored), and never written to the logs. Leaving the field empty when saving keeps the stored one. If the key ring is replaced, the settings say the password can no longer be read, and directory sign-in answers that the directory is unavailable until it is entered again.
- **Attempts.** Directory sign-ins have the same rate limit and lockout as password sign-ins: failures from one address lock that address out of the user name for a while, and failures from any address lock the user name after many more (`MaxFailedAttempts`, `AccountLockoutAttempts` and `LockoutDuration` in the `Accounts` configuration section, see [development.md](development.md)). A locked-out user gets the same answer as a wrong password.
- **Audit log.** Successful and failed sign-ins are written to the audit log as `LDAP` with the reason (`LDAP: wrong user name or password`, `LDAP: account disabled in the directory`, `LDAP: empty password`, `LDAP: directory`, or the account reason such as `LDAP: noAccount`). Neither the user name nor the password is kept for failed sign-ins, since a user may type one into the other's field ([audit-log.md](audit-log.md)).

## Turned-off accounts

- **Active Directory.** An entry with the *account disabled* bit (`0x2`) in `userAccountControl` is refused before its password is tried. When the directory refuses the password because the account is turned off, expired or locked (codes `533`, `532`, `701` and `775` in the error message), the audit log says so. The Active Directory filter below also leaves turned-off accounts out of the search.
- **OpenLDAP.** A user locked by the password policy overlay (`ppolicy`) cannot bind, so the sign-in is refused. To keep other entries out, add a condition to the user filter, for example `(!(pwdAccountLockedTime=*))` or membership of a group.

## Settings

| Setting | Meaning | Default |
|---|---|---|
| Server | Host name or IP address, without `ldap://` and without the port | none |
| Port | | 636 for LDAPS, 389 otherwise |
| Encryption | LDAPS, StartTLS or none | LDAPS |
| Check the server's certificate | | on |
| Trusted CA certificate | One or more CA certificates in PEM format | none |
| Service account DN | The account that finds users and reads their groups; it needs read access only. In Active Directory also `eqlio@example.org` | none |
| Service account password | Stored encrypted | none |
| Search base | Where users are searched for | none |
| User filter | Must contain `{username}` and find exactly one entry | `(&(objectClass=inetOrgPerson)(uid={username}))` |
| E-mail address attribute | | `mail` |
| Name attribute | Shown when testing a user and written to the API's log; Eqlio accounts have no name | `cn` |
| The directory's e-mail addresses are reliable | See [Linking and creating accounts](#linking-and-creating-accounts) | on |
| Groups | Not read; from an attribute of the user; or from a search for the groups that list the user | not read |
| Group attribute | For groups from an attribute | `memberOf` |
| Group search base | For groups from a search; the user search base when empty | none |
| Group filter | For groups from a search; `{dn}` stands for the user's DN and `{username}` for the user name, both escaped | `(&(objectClass=groupOfNames)(member={dn}))` |

### Testing

- **Test the connection** connects with the stored settings, binds as the service account and reads the search base. When it fails, it shows the reason the connection gave (in English), for example an unreachable server, a TLS or certificate error, a wrong service account password or a missing search base.
- **Test a user** looks a user name up with the stored settings and shows the entry's DN, e-mail address, name, groups, and the role and teams the user would get. With a password it also checks the password, as a sign-in would, without signing anyone in. It has the same rate limit as sign-ins.

Both use the saved settings, so save first.

## Linking and creating accounts

The rules are those of [single-sign-on.md](single-sign-on.md#linking-and-creating-accounts): an account already linked to the directory entry signs in; otherwise an account with the same e-mail address is linked, or a new one created when **First sign-in** allows it (for everyone, or for addresses of listed domains only). An invited user can accept the invitation by signing in with a directory account whose entry has the invited address.

The setting **The directory's e-mail addresses are reliable** (on by default) is the owner's statement about their directory. Turn it off when users can change their own address in the directory: then an address neither links an existing account nor creates one, and only accounts already linked to the directory sign in. An entry without an e-mail address cannot sign in until its account is linked.

## Role mapping and teams

With groups read, a group can be named by its full DN (`cn=eqlio-admins,ou=groups,dc=example,dc=org`) or by the value of its first part (`eqlio-admins`). As for OpenID Connect ([single-sign-on.md](single-sign-on.md#role-mapping)): with at least one mapping, the groups decide the role at every sign-in (the highest role any group maps to, viewer when none matches), owners are never changed, and a team's single sign-on group is matched against the same values ([teams.md](teams.md#single-sign-on-groups)). A user taken out of a group loses the role or team at the next sign-in.

Groups from an attribute are those the directory lists in the user's entry. Active Directory's `memberOf` lists direct memberships only; to include nested groups, use groups from a search with the filter `(&(objectClass=group)(member:1.2.840.113556.1.4.1941:={dn}))`. OpenLDAP fills `memberOf` only with the `memberof` overlay; without it, search for the groups. At most 1,000 groups are read.

## Turning off password sign-in

Password sign-in can be turned off from the directory settings too, under the same rule as for the other providers: only by an owner whose own account is linked to the directory, so sign in with the directory once first. Password sign-in is off while any provider has it turned off; removing the directory turns its setting off.

If the directory stops working while password sign-in is off, an owner turns it back on on the server, as described in [single-sign-on.md](single-sign-on.md#locked-out):

```sh
docker compose exec api dotnet Eqlio.Api.dll enable-local-sign-in
docker compose exec api dotnet Eqlio.Api.dll reset-password owner@example.org
```

`enable-local-sign-in` turns password sign-in back on for every provider.

## Setting up

Create a service account that may read users and groups and nothing else, and give it a long random password.

### Active Directory

| Setting | Value |
|---|---|
| Server | A domain controller, for example `dc1.example.org`, or the domain name `example.org` to reach any of them |
| Encryption and port | LDAPS on 636, or StartTLS on 389. The domain controllers need a certificate for LDAPS (from Active Directory Certificate Services or another CA); paste the issuing CA certificate when it is not trusted by the system |
| Service account DN | `eqlio-ldap@example.org` (the user principal name), or `CN=Eqlio LDAP,OU=Service Accounts,DC=example,DC=org` |
| Search base | `DC=example,DC=org`, or an organisational unit such as `OU=Staff,DC=example,DC=org` |
| User filter (sign in with the account name) | `(&(objectClass=user)(objectCategory=person)(sAMAccountName={username})(!(userAccountControl:1.2.840.113556.1.4.803:=2)))` |
| User filter (sign in with the account name or `name@example.org`) | `(&(objectClass=user)(objectCategory=person)(\|(sAMAccountName={username})(userPrincipalName={username}))(!(userAccountControl:1.2.840.113556.1.4.803:=2)))` |
| E-mail address attribute | `mail` (or `userPrincipalName` when it is the user's address) |
| Name attribute | `displayName` |
| Groups | From an attribute, `memberOf`; or from a search with the group filter `(&(objectClass=group)(member:1.2.840.113556.1.4.1941:={dn}))` to include nested groups |
| Role mapping | Group names (`cn`) such as `Eqlio Admins`, or full DNs |

In the user filter table, `\|` is the `|` character; it is escaped only for the table.

Use the global catalog ports (3269 for LDAPS, 3268 otherwise) when users come from several domains of a forest; the global catalog holds `memberOf` and `mail`, but not every attribute. A domain controller that requires LDAP signing or channel binding accepts LDAPS and StartTLS connections.

> These Active Directory settings were written from Microsoft's documentation of the attributes, the matching rules and the bind error codes. Eqlio's automated tests run against OpenLDAP; they have not been tried against a real Active Directory domain controller. Please report anything that does not work.

### OpenLDAP

| Setting | Value |
|---|---|
| Server and encryption | `ldap.example.org`, LDAPS on 636 or StartTLS on 389 |
| Service account DN | `cn=eqlio,ou=services,dc=example,dc=org`, with read access to `ou=people` and `ou=groups` in the server's ACLs |
| Search base | `ou=people,dc=example,dc=org` |
| User filter | `(&(objectClass=inetOrgPerson)(uid={username}))` |
| E-mail address attribute | `mail` |
| Name attribute | `cn` |
| Groups | From a search, group search base `ou=groups,dc=example,dc=org`, group filter `(&(objectClass=groupOfNames)(member={dn}))`; with `posixGroup` use `(&(objectClass=posixGroup)(memberUid={username}))`. With the `memberof` overlay, from the attribute `memberOf` |

## Not supported yet

- More than one directory, or failing over to a second server other than through a DNS name that points to several.
- Signing in with Kerberos or NTLM (integrated Windows sign-in), and SASL binds; Eqlio uses simple binds over TLS.
- Following referrals, and paged searches beyond 1,000 groups.
- Creating Eqlio accounts ahead of their first sign-in from the directory (synchronisation), and removing accounts whose directory entry was deleted. Such an account can no longer sign in with the directory; an administrator removes it or its role.
- Storing the user's name from the name attribute; Eqlio accounts have no name field.
