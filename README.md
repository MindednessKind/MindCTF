# MindCTF

MindCTF is a fork of [GZ::CTF](https://github.com/GZTimeWalker/GZCTF), an open source CTF platform based on ASP.NET Core.

> [!IMPORTANT]
>
> MindCTF is **not** an official GZCTF release and is not endorsed by the GZCTF authors. For the upstream project, documentation and support, please visit [GZTimeWalker/GZCTF](https://github.com/GZTimeWalker/GZCTF) and [https://gzctf.gzti.me/](https://gzctf.gzti.me/).

## About This Fork

This repository is maintained by [MindednessKind](https://github.com/MindednessKind). It is a full fork of the GZCTF source code, history and tags, and will carry fork-specific changes on top of it. Upstream documentation generally applies unless a change is documented here.

- Upstream project: [https://github.com/GZTimeWalker/GZCTF](https://github.com/GZTimeWalker/GZCTF)
- Upstream documentation: [https://gzctf.gzti.me/](https://gzctf.gzti.me/)
- License: GNU Affero General Public License v3.0 (AGPLv3) with restricted components — see [License](#license-) below.

> [!WARNING]
>
> **Upgrade and migration considerations:**
>
> 1. To upgrade the platform, simply pull the latest image and restart, and the database migration will be performed automatically.
> 2. In general, **downgrade** operations are not supported. Upgrading versions with a large time span may result in data incompatibility, so **please make sure to back up your data**.
> 3. After the upgrade, there may be new configuration items and changes in file structure.
> 4. If you are migrating from or to the upstream GZCTF project, please pay attention to whether the database structure has changed. **The database after the change does not support rollback to the original version**.
> 5. The community and the maintainers are not responsible for data loss, data incompatibility, and other issues.

## Features 🛠️

- Create highly customizable challenges

  - Type of challenges: Static Attachment, Dynamic Attachment, Static Container, Dynamic Container

    - Static Attachment: Shared attachments, any configured flag can be accepted.
    - Dynamic Attachment: The number of flags and attachments must be at least the number of teams. Attachments and flags are distributed according to the teams.
    - Static Container: Shared container templates, no dynamic flag is issued, and any configured flag can be submitted.
    - Dynamic Container: Automatically generate and issue flags through container environment variables, and flag of each team is unique.

  - Dynamic Scores

    - Curve of scores:

      $$f(S, r, d, x) = \left \lfloor S \times \left[r  + ( 1- r) \times \exp\left( \dfrac{1 - x}{d} \right) \right] \right \rfloor $$

      Where $S$ is the original score, $r$ is the minimum score ratio, $d$ is the difficulty coefficient, and $x$ is the number of submissions. The first three parameters can be customized to satisfy most of the dynamic score requirements.

    - Bonus for first three solves:
      The platform rewards 5%, 3%, and 1% of the current score for the first three solves respectively.

  - Disable or enable challenges during the competition, and release new challenges at any time.
  - Dynamic flag sharing detection, optional flag template, leet flag

- **Teams** score timeline, scoreboard. Teams can be grouped
- Dynamic container distribution, management, and multiple port mapping methods based on **Docker or K8s**
- **Real-time** competition notification, competition events and flag submission monitoring, and log monitoring based on SignalR
- SMTP email verification, malicious registration protection based on Cloudflare Turnstile
- Ban specific user, three-level user permission management
- Optional team review, invitation code, registration email restriction
- Writeup collection, review, and batch download in the platform
- Download exported scoreboard, export all submission records
- Monitor submissions and major event logs during the competition
- Challenges traffic forwarding based on **TCP over WebSocket proxy**, configurable traffic capture
- Cluster cache based on Redis, database storage backend based on PGSQL
- Storage backend based on local disk and **object storage (RustFS, S3, etc.)**
- Customizable global configuration, platform title, record information
- Support for **dark mode**, multiple languages, and custom themes
- Customizable **website footer**, **website favicon**, and **html description** for SEO
- Support metrics and distributed tracing
- And more...

## Plugins 🧩

MindCTF adds an in-process plugin system on top of GZCTF:

- Drop a .NET class library implementing `IGZCTFPlugin` into the `plugins/` directory.
- Use event hooks (submission checked, challenge solved, user registered), register
  services and background tasks, and expose custom HTTP controllers.
- Manage plugins under **Admin → Plugins** (enable/disable, inspect load errors).
- See [PLUGINS.md](./PLUGINS.md) for the API and a runnable sample plugin.

> Plugins are trusted code that runs with server permissions. Only install plugins you trust.

## SSO 🔐

MindCTF can require contestants to sign in through the comMonitor client instead of
platform-local passwords:

- The comMonitor agent opens a one-time platform entry link; the server verifies it with
  comMonitor-Server's `platform/exchange` endpoint and creates or binds the account.
- Administrators keep local password login by default, with an environment-variable
  emergency override.
- Configure it under **Admin → Settings → SSO**. See [SSO.md](./SSO.md) for the flow,
  configuration and account rules.

## Getting Started 🚀

Please refer to the [GZCTF documentation](https://gzctf.gzti.me/) for deployment, configuration and administration. The source tree in [`src/`](./src) contains the ASP.NET Core backend and the web frontend.

To build from source, you need the .NET SDK and Node.js toolchain required by the upstream project. See the upstream CI workflows in [`.github/workflows`](./.github/workflows) for the exact build steps.

## Demo 🗿

![index.webp](assets/images/index.webp)
![game.list.webp](assets/images/game.list.webp)
![game.challenges.webp](assets/images/game.challenges.webp)
![game.scoreboard.webp](assets/images/game.scoreboard.webp)
![admin.settings.webp](assets/images/admin.settings.webp)
![admin.challenges.webp](assets/images/admin.challenges.webp)
![admin.challenge.info.webp](assets/images/admin.challenge.info.webp)
![admin.challenge.flags.webp](assets/images/admin.challenge.flags.webp)
![admin.game.info.webp](assets/images/admin.game.info.webp)
![admin.game.review.webp](assets/images/admin.game.review.webp)
![admin.game.divisions.webp](assets/images/admin.game.divisions.webp)
![admin.teams.webp](assets/images/admin.teams.webp)
![admin.instances.webp](assets/images/admin.instances.webp)
![monitor.game.events.webp](assets/images/monitor.game.events.webp)
![monitor.game.submissions.webp](assets/images/monitor.game.submissions.webp)

## Contributors 👋

MindCTF is based on the work of the GZCTF contributors:

<a href="https://github.com/GZTimeWalker/GZCTF/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=GZTimeWalker/GZCTF" />
</a>

## License 📄

GZCTF, and therefore this fork, is dual-licensed:

1.  **Core Source Code**: Licensed under the **GNU Affero General Public License v3.0 (AGPLv3)**. This covers the main part of the project, granting you broad freedoms to use, modify, and distribute. See `LICENSE.txt` for details.

2.  **Restricted Components**: Licensed under the custom **GZCTF Restricted License** (`LicenseRef-GZCTF-Restricted`).
    - **Usage and Distribution Permitted**: You are free to use and redistribute the components as-is (unmodified), provided that all copyright notices and the license text are preserved.
    - **Modification and Deletion Prohibited**: You **may not modify, delete, create derivative works of, or reverse-engineer** these components without explicit written permission from the author.
    - **File List**: The complete list of Restricted Components is defined in the `PROPRIETARY_COMPONENTS.md` file.
    - **Full License Text**: Please refer to `license/LicenseRef-GZCTF-Restricted.txt` for the detailed terms.

When deploying a **modified version** of GZCTF as a public service, you are required to:

- Retain the original copyright and attribution information in a prominent location, such as the website footer.
- State the version of GZCTF being used and its license.
- Provide a link to the original repository and the original license text.

### Trademarks & Brand

- The "GZCTF" / "GZ::CTF" names, logos, and related brand assets are trademarks of the original author.
- Usage is governed by `TRADEMARKS.md`. Descriptive references (e.g., "Forked from GZCTF") are permitted, but no official endorsement should be implied.

See also the `NOTICE` file for consolidated copyright and trademark statements.
