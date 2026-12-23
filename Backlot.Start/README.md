```
  ____    _    ____ _  ___     ___ _____ 
 | __ )  / \  / ___| |/ / |   / _ \_   _|
 |  _ \ / _ \| |   | ' /| |  | | | || |  
 | |_) / ___ \ |___| . \| |__| |_| || |_ 
 |____/_/   \_\____|_|\_\_____\___/ |_(_)                                                              
```
# Starter kit

This is a starterkit template for building web apis with Backlot.Web.
If you like to use Backlot in other applications like a console application or your existing CMS installation. Start with using Backlot.Core and scaleup with the packages you need.

## NuGet feed

The `Backlot.*` packages are hosted on Backlot's GitHub Packages feed. Final versions are hosted on nuget.org. The included `nuget.config` already points at Gh package feed, but the feed is private,
so restore needs credentials once per machine — a GitHub PAT with the `read:packages`
scope:

```bash
dotnet nuget update source backlot-github \
  --username <your-github-user> \
  --password <PAT-with-read:packages> \
  --store-password-in-clear-text
```

This writes to your user-profile NuGet config, not to the project — don't commit the
PAT. In CI, supply it from your secret store instead.

The framework references in `Backlot.Start.csproj` float via the `BacklotVersion`
property using the universal wildcard (`*-*`):
* **Stable feeds (e.g., nuget.org):** When restoring against feeds hosting only stable releases, NuGet resolves the newest stable build.
* **Pre-release feeds (e.g., GitHub Packages):** When restoring against feeds hosting developmental packages, NuGet resolves the newest build, including alpha or beta prereleases.

### Pinning Package Versions

If you need deterministic builds or want to isolate your project from upstream changes, you can pin the `Backlot.*` package versions using any of the following approaches:

#### 1. Project file (permanent)
Edit `Backlot.Start/Backlot.Start.csproj` directly to set an exact version:
```xml
<PropertyGroup>
    <BacklotVersion>0.1.0</BacklotVersion>
</PropertyGroup>
```

#### 2. Command line (transient override)
Pass the `BacklotVersion` property as an argument during restore, build, or run without modifying the project file:
```bash
dotnet restore -p:BacklotVersion=0.1.0
dotnet build -p:BacklotVersion=0.1.0
dotnet run -p:BacklotVersion=0.1.0
```

#### 3. Centralized solution props (`Directory.Build.props`)
To enforce a unified version across multiple projects in a solution, define `BacklotVersion` in a `Directory.Build.props` file in your repository root:
```xml
<Project>
    <PropertyGroup>
        <BacklotVersion>0.1.0</BacklotVersion>
    </PropertyGroup>
</Project>
```

## WebDirector.cs

The Director coordinates the entire application. This role involves envisioning, instructing, and unifying various parts to create a seamless performance.
A default web director is added to you solution and configured with the defaults. It's important you change the SecretKey f.e. with a guid. For production purposes we advice you to make this SecretKey configurable in an Azure Keyvault or something similair. 

## Configuration

**env.jsonsettings.json**
The prefix of the jsonsettings.json has to match the environment name.
In below example this is 'local' and therefor the local.jsonsettings.json is used.

```csharp
new JsonSettingsManager("local", fs),
```

If you add secrets to it, make sure to .gitignore this file. It is however advisable to use Azure keyvault or something similair for sensitive information.

## Logging

We advice you to use Serilog with Seq. Within Program.cs we added some optional configuration for that.
Since we use default Microsoft.Extensions.Logging you can configure logging the way you want.

## Authentication

The Backlot.Start is using Backlot.Authentication.Basic. We advice you to use a different authentication provider for production environments like provided by [Backlot.Authentication.Bearer](https://github.com/backlot-software/Backlot.Authentication.Bearer).

For Basic Authentication the `usersandgroups.json` need to contain a hashed version of a password. We also advice you to ignore this file in your .gitignore.

Example:

```json
{
  "Users": [
    {
      "Id": "admin@testmail.backlot.software",
      "SystemAdmin": true,
      "Settings" : {
        "pw" : "..."
      }
    },
    ... optional other users
  ],
  "Groups": [
    {
      "Id": "Admin",
      "Users": [
        .. add the optional other users with admin access.
      ]
    },
    {
      "Id": "Users",
      "Users": [
        .. add all other users to this default group.
      ]
    }
  ]
}
```
Below a [NetPad](https://github.com/tareqimbasher/NetPad) script to calculate the hashed password and an authentication header. 
```csharp
var pw = "changeme01";
var user = "admin@testmail.backlot.software";
// ---
var bytes = Encoding.UTF8.GetBytes(pw);
var hash = SHA256.HashData(bytes);
$"\"pw\": \"{Convert.ToBase64String(hash)}\"".Dump();
var bytes2 = Encoding.UTF8.GetBytes($"{user}:{pw}");
$"Authorization: Basic {Convert.ToBase64String(bytes2)}".Dump();
```
## Backlot Studio

Every Backlot web host built with `BuildWebApp` mounts [Backlot Studio](https://www.backlot.software)
— the management UI — at `/studio`. Nothing to wire up: run the project and browse there, then sign
in with one of the users from `usersandgroups.json`.

From there you can browse every registered scenario with its request and response examples, inspect
and search roles, follow relations, edit configuration, and fire raw API requests from the built-in
client.

To move it elsewhere, or point it at an API in another process, add a `BacklotStudio` section to
`appsettings.json`:

```json
"BacklotStudio": {
  "PathPrefix": "/studio"
}
```
