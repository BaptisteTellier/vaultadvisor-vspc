# Installing Vault Advisor for VSPC

How to install the plugin **Vault Advisor** and check that it works.

## 1. Requirements

- Veeam Service Provider Console **9.4**, on Windows.
- A **Portal Administrator** account for the installation. The plugin reads VSPC with an API key that gets the rights of the account that installs it.
- Local port **33321** free on the VSPC server. It accepts only connections that present VSPC's certificate, and needs no firewall rule.
- For the **Vaults** page: VSPC connected to Veeam Data Cloud Vault.

The plugin sends nothing outside VSPC.

---

## 2. Get the package

Download `BaptisteTellier.Plugin.VaultAdvisor.<version>.nupkg` from the [latest release](https://github.com/BaptisteTellier/vaultadvisor-vspc/releases/latest). Compare its checksum with the one GitHub shows for the file:

```powershell
Get-FileHash .\BaptisteTellier.Plugin.VaultAdvisor.0.2.1.nupkg
```

Every release is signed with the same certificate, `CN=Vault Advisor for VSPC, O=Baptiste Tellier`. Its SHA-256 fingerprint is:

```
FBF2DD5B4B31B8FB5B3C1D4C2FE813F0BCB83E5149C914F2D8F0C15AC8F00D5A
```

To read the signer of a package, with the .NET SDK:

```powershell
dotnet nuget verify --all .\BaptisteTellier.Plugin.VaultAdvisor.0.2.1.nupkg -v n
```

The first *SHA256 hash* must be that fingerprint. The error `NU3018` is expected: the certificate is self-signed.

---

## 3. Install it in VSPC

1. Sign in to the VSPC portal as a **Portal Administrator**.
2. Open **Configuration**, then **Plugin Library > Catalog**.
3. Click **Upload Custom Plugin** and choose the package.
4. Follow the installation in the notification bell.
5. Open **Vault Advisor**. Its **Getting started** page explains the plugin, and chooses which pages also appear in the *Home* menu of the portal. Reload the portal to see its menu change.

**To update**, install the package with the higher version over the old one. VSPC refuses a lower version. Your prices, settings and notes stay.

---

## 4. Check the installation

1. In **Settings**, enter your cost and sale price for a TB and month. Without a price, no amount is shown and no proposal can be made.
2. Open the **Dashboard**. The first read starts by itself after about 30 seconds and can take some minutes, more with many restore points. **Read data now** starts one at any time.
3. In **Opportunities**, open a tenant you know and compare the last full and the daily increment of a machine with Veeam Backup & Replication.

The trend of a vault needs a week of data.

---

## 5. Troubleshooting

| Symptom | Likely cause | What to do |
|---|---|---|
| The installation fails on the signature | The package was changed after it was signed, or your VSPC refuses self-signed certificates | Download it again and compare its checksum. |
| The plugin stays "Disconnected" | The service did not start, or another program uses port 33321 | Read `logs` in `%ProgramData%\Veeam\Veeam Availability Console\Plugins\Vault Advisor`, then disable and enable the plugin. |
| "The data could not be read from VSPC" | The plugin's API key is missing, or is not a Portal Administrator's | Change the REST API key of the plugin in the catalog, as a Portal Administrator. |
| Machines show *estimated* | VSPC has no full or fewer than six increments of them in the last 45 days, or several machines share one backup file | Nothing, or wait for more backups. |
| No vaults | VSPC is not connected to Veeam Data Cloud Vault | Connect it. The other pages work without it. |
| No amounts | There is no sale price for the edition | Enter it in **Settings**. |
| A tenant is missing in **Opportunities** | All its machines have a second copy, or it is *Won* or *Refused* | Set **Show** to *All*. |
