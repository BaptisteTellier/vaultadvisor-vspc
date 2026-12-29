# Vault Advisor for VSPC

A plugin for **Veeam Service Provider Console (VSPC) 9.4** that finds the tenants whose backups exist only once, estimates what a copy in **Veeam Data Cloud Vault** would hold and earn, and follows the vaults you already have.

> This is a community project, not a Veeam product. Veeam does not support it. Try it in a lab first.

![Dashboard](docs/images/dashboard.png)

*All screenshots show sample data, with invented tenants and prices.*

## Pages

| Page | What it does |
|---|---|
| **Getting started** | Explains the plugin, and chooses which pages also appear in the *Home* menu of VSPC. |
| **Dashboard** | Tenants and machines without a second copy, the storage to propose, the possible revenue and margin, and the vaults to look at. |
| **Opportunities** | One line for each tenant with machines to copy: estimated size, revenue, margin, and where you stand with the tenant. |
| **Vaults** | How full each storage vault is, how it grows, and when its quota is reached. |
| **Simulator** | The size and the price of a copy over 12 to 60 months, and a PDF proposal for the tenant, in English or French. |
| **Settings** | Your cost and sale price, the default retention, the schedule and the alarms. |

## Screenshots

**Opportunities**: the tenants with machines to copy, and where you stand with each.

![Opportunities](docs/images/opportunities.png)

**A tenant**: its machines, with the last full and the daily increment that the estimate starts from.

![The machines of a tenant](docs/images/opportunity.png)

**Simulator**: the size, the revenue and the margin over the years.

![Simulator](docs/images/simulator.png)

**The proposal**: a PDF for the tenant, with your sale price and without your cost.

<img src="docs/images/proposal.png" alt="A proposal" width="520">

**Vaults**: how full they are, and when the quota is reached.

![Vaults](docs/images/vaults.png)

**Settings**: your prices, the default retention and the alarms.

![Settings](docs/images/settings.png)

## How it works

Once a day the plugin reads the protected machines, their restore points, the repositories and the storage vaults through VSPC's REST API. **It only reads**: it never creates or changes a vault, a job or a quota.

**Which machine has a second copy.** One that has a backup copy, or whose backup is on a scale-out repository or in Veeam Data Cloud Vault. VSPC does not tell where a repository stands, so a scale-out repository in the same building counts too.

**How the size is estimated.** From the last full backup and the last six increments of each machine. A machine without them is estimated from its source data, and the pages show which is which. Weekly, monthly and yearly restore points and the immutability overhead follow rules derived from the results of Veeam's public calculator. The vault keeps every copy immutable for at least 30 days, so a shorter retention counts as 30.

The result is an estimate. Compare it with your own sizing before you send a proposal.

## What a proposal shows

What was found, the volume and your sale price. It never shows your cost or your margin.

## Not included

Computers whose Veeam Agent only VSPC manages, file shares, object storage, cloud machines and Microsoft 365. There is one price for each edition: the plugin does not tell core from non-core regions.

## Requirements

- VSPC 9.4, and a **Portal Administrator** who installs the plugin. Only Portal Administrators can use it, because it shows every tenant and what you earn.
- For the **Vaults** page: VSPC connected to Veeam Data Cloud Vault. The other pages work without it.

## Install

1. Download `BaptisteTellier.Plugin.VaultAdvisor.<version>.nupkg` from the **[latest release](https://github.com/BaptisteTellier/vaultadvisor-vspc/releases/latest)**.
2. In VSPC, open **Configuration > Plugin Library > Catalog > Upload Custom Plugin** and choose the file.
3. Open **Vault Advisor > Settings** and enter your prices.

The requirements in detail, the checks and the troubleshooting are in **[docs/INSTALL.md](docs/INSTALL.md)**.

## License

- The code of this project is under the [MIT License](LICENSE), with the exceptions in [NOTICE.md](NOTICE.md).
- The Veeam UI Kit, which the built package includes, is **not** covered by the MIT License. It is Veeam's proprietary UI Kit, licensed under [LICENSE-VEEAM-SDK.txt](LICENSE-VEEAM-SDK.txt).
- Veeam's plugin SDK is not covered by the MIT License either, and this repository does not publish it. The parts of it that the package needs to run stay the property of Veeam.

Veeam, Veeam Service Provider Console and Veeam Data Cloud Vault are trademarks of Veeam Software.
