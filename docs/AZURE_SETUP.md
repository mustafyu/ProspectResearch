# Setting up Azure and Azure DevOps

This guide sets up everything the pipeline (`azure-pipelines.yml`) needs to deploy the API to Azure, for someone doing it the first time. Do the steps **in this order**: later steps use the names created in earlier ones. Each step ends with **"It worked if…"** so you can check before moving on.

Azure's and Azure DevOps' screens change now and then. If a button has moved, look for the same words nearby, or use the search box at the top of the page.

**The names used everywhere (type them exactly like this, they're written into the pipeline):**

| What | Name |
|---|---|
| Resource group | `rg-prospectresearch-demo` |
| Budget | `prospectresearch-monthly` |
| Azure DevOps project | `ai-prospect-research` (only the guide uses this name; the pipeline works in any project) |
| Service connection | `prospectresearch-azure` |
| Variable group | `prospectresearch-secrets` |
| Environment | `production` |

What it costs: nothing on the setup in this repo. The App Service Plan uses the **F1 (Free)** tier (see "Why F1, and when to use B1" below). Azure DevOps is free for one pipeline running at a time. The AI (Claude) costs nothing on Azure, because its key isn't set. The budget alert in step 3 is still worth setting up: it warns you if something starts costing money, for example after a switch to B1.

### Why North Europe

Two regions didn't work on the free trial subscription:

- **Norway East** has **0 App Service quota**, even for the Free tier, so deploying there fails with `SubscriptionIsOverQuotaForSku`.
- **West Europe** (the Netherlands) **isn't accepting new customers**.

**North Europe** (Ireland) passed the portal's validation, so `infra/main.bicepparam` sets `location = 'northeurope'`: the App Service Plan and the Web App (with its database) run in North Europe. That's still inside the EU/EEA, so the data stays under the same rules (GDPR). The resource group stays in **Norway East**: a resource group is only a folder that holds information about its resources, and the resources in it may live in other regions. Requests from Norway take a few milliseconds longer, which you won't notice.

To move the app to Norway East later (for example after upgrading to pay-as-you-go), change `location` in `infra/main.bicepparam`. A plan and an app can't move between regions, so delete both in the portal first (the database on Azure starts empty again), then push: the pipeline creates them in the new region.

### Why F1, and when to use B1

A **free trial subscription has a quota of 0 for Basic (B1) App Service plans**, so deploying B1 fails with `SubscriptionIsOverQuotaForSku`. That's why `infra/main.bicepparam` sets `skuName = 'F1'`. F1 is free but limited:

- **No "Always On":** App Service unloads the app after about 20 minutes without requests, and wakes it at the next request (the first answer then takes a few seconds). The background collector (TED, Doffin, NAV, Brønnøysund) only runs while the app is awake, so on F1 the data is collected less reliably. The Bicep turns Always On off by itself when the tier is F1.
- **60 CPU minutes a day and 1 GB of storage.** When the CPU minutes are used up, App Service stops the app until the next day (you'll see "403 – This web app is stopped"). The database is small (about 15 MB), so the storage is fine.

To use **B1** (about USD 13 a month, close to NOK 150; check the [pricing page](https://azure.microsoft.com/pricing/details/app-service/linux/) for North Europe): either upgrade the subscription to **pay-as-you-go** (portal: **Subscriptions** → your subscription → **Upgrade**), or ask for more quota (portal: search **Quotas** → **App Service** → request an increase for Basic in North Europe). Then change `skuName` to `'B1'` in `infra/main.bicepparam`, commit and push: the pipeline moves the app to B1 and switches Always On on.

---

## Step 0: What you need first

1. **An Azure subscription.** Go to [portal.azure.com](https://portal.azure.com) and sign in. If you don't have a subscription, create one at [azure.microsoft.com/free](https://azure.microsoft.com/free). The free trial is enough: this setup uses the free F1 tier.
2. **An Azure DevOps organization.** Go to [dev.azure.com](https://dev.azure.com) and sign in with the **same Microsoft account**. If it asks you to create an organization, do it (any name, region Europe).
3. **Your Doffin key** (the "Public API" key). To see it on your PC, run this in PowerShell (only in your own terminal, never paste it anywhere public):
   ```powershell
   [Environment]::GetEnvironmentVariable('DOFFIN_API_KEY','User')
   ```
4. **The `main` branch on GitHub**, with `azure-pipelines.yml` and the `infra` folder in it.
5. **Free build minutes for Azure DevOps.** New organizations sometimes get no free Microsoft-hosted build machine until they ask for one. Ask now, because it can take a few working days: fill in the form at [aka.ms/azpipelines-parallelism-request](https://aka.ms/azpipelines-parallelism-request) (choose "private project"). You can do steps 1–8 while you wait.

**It worked if:** you can open the Azure portal and see your subscription under **Subscriptions**, and dev.azure.com shows your organization.

---

## Step 1: Let your subscription use App Service

New subscriptions sometimes haven't switched on App Service yet. The pipeline's login only has rights inside one resource group, so it can't switch it on by itself; you do it once.

1. In the Azure portal, type **Subscriptions** in the search box at the top and open it.
2. Click your subscription.
3. In the menu on the left, under **Settings**, click **Resource providers**.
4. In the filter box, type `Microsoft.Web`.
5. If its status is **NotRegistered**, select it and click **Register** at the top.

**It worked if:** after a minute (click **Refresh**), `Microsoft.Web` says **Registered**.

---

## Step 2: Create the resource group

A resource group is a folder in Azure for everything that belongs together. Deleting it later deletes everything in it (and stops all costs).

1. In the search box at the top, type **Resource groups** and open it.
2. Click **+ Create**.
3. **Subscription:** your subscription.
4. **Resource group:** `rg-prospectresearch-demo`
5. **Region:** `Norway East` (only the resource group; the app itself runs in North Europe, see "Why North Europe" at the top)
6. Click **Review + create**, then **Create**.

**It worked if:** a notification says "Resource group created", and `rg-prospectresearch-demo` is in the list. It's empty for now: the pipeline fills it.

---

## Step 3: Budget alert (an e-mail before costs pass NOK 150 a month)

A budget doesn't stop Azure from charging. It sends you an e-mail when costs reach a level you choose, so nothing surprises you.

1. In the search box at the top, type **Budgets** and open **Budgets** (it's part of Cost Management).
2. At the top it shows a **Scope**. Click it and choose your **subscription** (not the resource group), so the budget counts everything you pay for. Click **Select**.
3. Click **+ Add**.
4. Fill in:
   - **Name:** `prospectresearch-monthly`
   - **Reset period:** Monthly
   - **Creation date:** this month; **Expiration date:** leave as it is (or pick a date a few years ahead)
   - **Amount:** `150`. The amount is in your subscription's billing currency, shown next to the box. If it says NOK, type 150. If it says USD or EUR, type the amount that's about NOK 150 (around 14 USD or 13 EUR; check today's rate).
5. Click **Next**.
6. Under **Alert conditions**, add two lines:
   - **Type:** Actual, **% of budget:** `80` (an e-mail when you've really spent about NOK 120)
   - **Type:** Forecasted, **% of budget:** `100` (an e-mail when Azure expects you to pass NOK 150 by the end of the month)
7. Under **Alert recipients (email)**, type your e-mail address.
8. Click **Create**.

**It worked if:** `prospectresearch-monthly` is in the list of budgets with the amount 150. Azure checks costs about once a day, so an alert can come up to a day late. The first real numbers appear a day or two after the first deploy.

---

## Step 4: Create the Azure DevOps project

1. Go to [dev.azure.com](https://dev.azure.com) and open your organization.
2. Click **+ New project** (top right).
3. **Project name:** `ai-prospect-research`
4. **Visibility:** Private
5. Click **Create**.

**It worked if:** you see the project's page, with **Pipelines** in the menu on the left. (Your code stays on GitHub; you won't use **Repos** here.)

---

## Step 5: The service connection (how the pipeline logs in to Azure)

The pipeline needs its own login to Azure. A service connection is that login. It only gets the **Contributor** role on **one** resource group, so even if it leaked, it couldn't touch anything else (least privilege). It uses "workload identity federation": no password is stored anywhere.

1. In your project, click **Project settings** (bottom of the menu on the left).
2. Under **Pipelines**, click **Service connections**.
3. Click **Create service connection** (or **New service connection**).
4. Choose **Azure Resource Manager**, then **Next**.
5. Fill in:
   - **Identity type:** App registration (automatic)
   - **Credential:** Workload identity federation
   - **Scope level:** Subscription
   - **Subscription:** your subscription (sign in again if it asks)
   - **Resource group:** `rg-prospectresearch-demo`
   - **Service connection name:** `prospectresearch-azure`
   - **Security:** leave **Grant access permission to all pipelines** unchecked. You'll allow the pipeline once, at its first run (step 9).
6. Click **Save**.

**It worked if:** `prospectresearch-azure` is in the list of service connections. If saving fails with a permissions error: your account must be **Owner** of the subscription (or of the resource group), because Azure DevOps gives the connection its role there.

---

## Step 6: The variable group (where the secrets live)

Secrets never go into git. The pipeline reads them from a variable group in Azure DevOps, marked secret, so they're hidden in every log.

1. In the menu on the left, click **Pipelines**, then **Library**.
2. Click **+ Variable group**.
3. **Variable group name:** `prospectresearch-secrets`
4. Under **Variables**, click **+ Add**:
   - **Name:** `DOFFIN_API_KEY`
   - **Value:** your Doffin key (step 0)
   - Click the **lock icon** next to the value, so it becomes secret.
5. Leave **Allow access to all pipelines** off.
6. Click **Save** at the top.

**It worked if:** the variable shows `DOFFIN_API_KEY` with the value `********`.

Don't add `ANTHROPIC_API_KEY` or `NAV_API_TOKEN` now: the AI stays off on Azure, and the API uses NAV's public test token. When you want them later, add them here as secrets **and** uncomment their lines in `azure-pipelines.yml` (in the `env:` list of the "Deploy infrastructure" step).

---

## Step 7: The environment `production` (deploy history and approvals)

An environment records every deploy (what, when, from which commit), and can ask for your OK before a deploy starts.

1. Click **Pipelines**, then **Environments**.
2. Click **Create environment** (or **New environment**).
3. **Name:** `production`; **Resource:** None.
4. Click **Create**.
5. Optional, recommended while you learn: on the environment's page, click **⋮** (top right), then **Approvals and checks**, **+**, **Approvals**, add yourself as approver, and click **Create**. Then every deploy waits for your click.

**It worked if:** `production` is in the list of environments (with no deployments yet).

---

## Step 8: Connect the pipeline to GitHub

1. Click **Pipelines**, then **Pipelines**, then **Create Pipeline** (or **New pipeline**).
2. **Where is your code?** Choose **GitHub** (YAML).
3. GitHub opens. Sign in, and when it asks to install **Azure Pipelines**, choose **Only select repositories**, pick `mustafyu/ProspectResearch` and click **Approve & install**.
4. Back in Azure DevOps, choose the repository `mustafyu/ProspectResearch`.
5. **Configure your pipeline:** choose **Existing Azure Pipelines YAML file**.
6. **Branch:** `main`; **Path:** `/azure-pipelines.yml`. Click **Continue**.
7. You see the YAML. Click **Run** (if there's an arrow next to it, **Run** is the default).

**It worked if:** a run starts with two stages: **Build and test** and **Deploy to Azure**.

---

## Step 9: The first run

1. **Build and test** runs first (a few minutes).
   **It worked if:** it turns green, and the **Tests** tab of the run shows all tests passed (420 or more).
2. **Deploy to Azure** then stops with "This pipeline needs permission to access resources". That's step 5's and 6's "don't allow all pipelines" doing its job. Click **View**, then **Permit** for each one: the service connection `prospectresearch-azure`, the variable group `prospectresearch-secrets` and the environment `production`. If you added an approval in step 7, also click **Review** → **Approve**.
3. The deploy steps run:
   - **Deploy infrastructure (Bicep):** the log shows the "what-if": on the first run, `+ Create` for the App Service Plan and the Web App.
   - **Deploy the API:** uploads the package.
   - **Smoke test (/health):** tries the app until it answers. The first start can take a minute or two.

**It worked if:** the whole run is green and the last step says `Healthy: https://app-prospectresearch-demo-….azurewebsites.net/health answered 200.`

---

## Step 10: Look at it in Azure

1. In the portal, open **Resource groups** → `rg-prospectresearch-demo`. You should see two things: an **App Service plan** (`plan-prospectresearch-demo`) and an **App Service** (`app-prospectresearch-demo-…`).
2. Click the App Service. On **Overview**, the **Default domain** is the API's address. Open it with `/health` at the end: the page says `Healthy`.
3. Live logs: in the App Service's menu, **Monitoring** → **Log stream**. You'll see the collector start (TED, Doffin, NAV, Brønnøysund). The first run reads 24 months back and takes about half an hour; it runs again every 6 hours.
4. **Monitoring** → **Health check** shows that App Service pings `/health`.
5. **Settings** → **Environment variables** shows the app's settings: `Database__Path`, `Collector__Enabled`, `DOFFIN_API_KEY` (hidden value), and so on. They come from Bicep: change them in `infra/`, not here, or the next deploy puts them back.

---

## Step 11: The first admin and invite codes on Azure

The database on Azure starts empty: no users. Users are created with the same console commands as on your PC (`create-admin`, `create-invite`, `list-invites`, `reset-password`). The pipeline puts the console app in the package too, in a folder called `console` next to the API, and you run it through SSH: a terminal on the app's own machine, opened in the browser.

1. In the portal, open the App Service (`app-prospectresearch-demo-…`).
2. In its menu, under **Development Tools**, click **SSH**, then **Go →**. A black terminal opens in a new tab.
3. Go to the console app's folder:
   ```bash
   cd /home/site/wwwroot/console
   ```
4. Create yourself as admin. **Always add `--database /home/data/prospects.db`**: that's the database the API uses (`Database__Path`). Without it, the console app makes a new, empty database somewhere else, and the API never sees the user.
   ```bash
   dotnet ProspectResearch.Console.dll create-admin --database /home/data/prospects.db
   ```
   It asks for your e-mail, name and a password twice (at least 10 characters; nothing shows while you type it).
5. Make an invite code for each tester:
   ```bash
   dotnet ProspectResearch.Console.dll create-invite --database /home/data/prospects.db
   ```
6. Check what's there:
   ```bash
   dotnet ProspectResearch.Console.dll list-invites --database /home/data/prospects.db
   ```

**It worked if:** `create-admin` says `Admin account created for <your e-mail>.`, and `list-invites` shows your codes. A user who forgot their password: `reset-password` with the same `--database`.

Logging in needs the website, which isn't on Azure yet: the users and codes are ready for when it is. The database is on `/home`, so they survive restarts and new deploys.

From now on, every push to `main` builds, tests and deploys by itself (other branches are only built and tested), and every pull request into `main` is built and tested (shown as a check on GitHub).

---

## When something goes wrong

| What you see | What it means and what to do |
|---|---|
| "No hosted parallelism has been purchased or granted" | The free build machine from step 0.5 isn't granted yet. Wait for Microsoft's e-mail, then click **Run new**. |
| `MissingSubscriptionRegistration` for `Microsoft.Web` | Step 1 wasn't done (or not finished): register `Microsoft.Web`, then click **Rerun failed jobs**. |
| `SubscriptionIsOverQuotaForSku`, or "Operation cannot be completed without additional quota" | Your subscription can't run that tier in that region (a free trial has no B1 quota, and no App Service quota at all in Norway East). Use `skuName = 'F1'` and `location = 'northeurope'` in `infra/main.bicepparam` (the settings here), or see "Why North Europe" and "Why F1, and when to use B1" at the top. |
| A region "is not accepting new customers" or isn't offered | That region is closed to new subscriptions (West Europe was, in November 2026). Pick another region that passes the portal's validation, and set it as `location` in `infra/main.bicepparam`. |
| "... already exists in location ..." / "LocationNotAvailable" / the location can't be changed | A plan or app with the same name already exists in another region. Delete it (portal: the resource group → the resource → **Delete**) and run the pipeline again. |
| "403 – This web app is stopped" (on F1) | The Free tier's 60 CPU minutes for today are used up. The app starts again by itself the next day. |
| `The pipeline is not valid. ... service connection prospectresearch-azure could not be found` | The name in step 5 doesn't match exactly. Rename the connection, or change `azureServiceConnection` at the top of `azure-pipelines.yml`. |
| The run waits forever on the Deploy stage | It's waiting for permission or approval: open the run and look for **View** / **Review** (step 9). |
| The smoke test fails after 5 minutes | Open **Log stream** (step 10) to see why the app doesn't start. Run the pipeline again after fixing it. |
| SSH: `dotnet: command not found`, or the `console` folder is missing | The app was deployed before the console app was added to the package (2026-11-30): run the pipeline again. If **SSH** is greyed out on the Free tier, use **Advanced Tools** → **Go** → **SSH** (Kudu) instead. |
| You can't log in with the admin you made | It was probably made without `--database /home/data/prospects.db` (step 11): make it again with it. |
| Doffin errors (401) in the log stream | The Doffin key in step 6 is wrong or missing. Fix it and run the pipeline again (it sets the app's settings on every deploy). |

## Cleaning up

To stop all costs: open **Resource groups** → `rg-prospectresearch-demo` → **Delete resource group**, type its name and confirm. The pipeline creates everything again on its next run, but with an empty database.
