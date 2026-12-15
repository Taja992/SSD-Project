# VMS — Vulnerability Management System

A small app for tracking security bugs ("findings") in software: someone
reports a bug, an analyst sorts it, a developer fixes it.

This is a Secure Software Development exam project. **You are invited to
attack it**

---

## Start the app (one command)

Open a terminal and paste **one** of these. It makes a folder called
`vms-test` wherever your terminal is, and puts everything inside it.

**Mac / Linux / Git Bash:**

```bash
mkdir -p vms-test && cd vms-test && curl -fsSL https://codeload.github.com/Taja992/SSD-Project/tar.gz/main | tar -xz --strip-components=1 SSD-Project-main/pentest && cd pentest && docker compose up
```

**Windows PowerShell:**

```powershell
mkdir -Force vms-test | Out-Null; cd vms-test; curl.exe -fsSL -o vms.tgz https://codeload.github.com/Taja992/SSD-Project/tar.gz/main; tar -xzf vms.tgz --strip-components=1 SSD-Project-main/pentest; cd pentest; docker compose up
```

The first start takes a few minutes. Leave the terminal open — when the
scrolling slows down, open **<http://localhost:5173>** in your browser.

---

## Log in

Every password is `1234`.

| Username | Role | Allowed to |
|---|---|---|
| `analyst.test` | Analyst | Create, edit and sort any finding |
| `dev.test` | Developer | Read everything, edit **only** findings assigned to them |
| `pm.test` | PM (Project Manager) | Same as Analyst |
| `auditor.test` | Auditor | Read everything, change **nothing** |

The app starts with 12 fake findings, so there is something to look at.

---

## What to try

The rules in the table above are the target. Try to break them:

- Log in as `dev.test` and change a finding that is **not** assigned to you
- Log in as `auditor.test` and change **anything**
- Put HTML or JavaScript in a finding and see if it runs
  (e.g. `<img src=x onerror=alert(1)>`)
- Find a reporter's email address anywhere in the app or its responses
- Get into the app without a valid login
- Signed out, open <http://localhost:5173/report> — the one form that needs no
  login. Try to set a finding's severity or status through it, flood it, or
  get your report back out
- Open the dashboard (the first page after login) as each role. It should
  show counts only — try to get a title, description or email out of
  `/api/dashboard`, or reach it without a login

Tip: the browser's **DevTools → Network** tab shows every request the app
sends. You can copy one, change it, and send it again — the buttons in the
page are not the only way in.

**Before you start, read the rules** — what is in scope, and what is already
known so you don't report it: [`pentest/README.md`](pentest/README.md)

---

## Stop the app

Press `Ctrl+C` in the terminal. That stops the app but keeps its data, so
`docker compose up` from the same folder starts it again where you left off.

### Remove everything

Run these from inside `vms-test/pentest`, the folder the start command left
you in.

**1. Delete the containers and their data:**

```bash
docker compose down -v
```

**2. Delete the downloaded files.** This goes up two folders and deletes
`vms-test`:

**Mac / Linux / Git Bash:**

```bash
cd ../.. && rm -rf vms-test
```

**Windows PowerShell:**

```powershell
cd ..\..; Remove-Item -Recurse -Force vms-test
```

**3. (Optional) Delete the downloaded images** to free about 1 GB of disk space:

```bash
docker rmi ghcr.io/taja992/ssd-project/vms-api:main ghcr.io/taja992/ssd-project/vms-web:main quay.io/keycloak/keycloak:26.0 postgres:16.4-alpine
```

Skip step 3 if you use Keycloak or Postgres images in other projects. If you
keep them, the next start is faster.
