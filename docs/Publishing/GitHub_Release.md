# GitHub Release — checklist & notes template

How to cut a release on GitHub. Pairs with [Publish.md](Publish.md) (which
produces the artifacts this step uploads). The release description is rendered
from [release-notes.template.md](release-notes.template.md) by
`build/gen-release-notes.ps1`.

---

## Checklist

1\. Build the artifacts per [Publish.md](Publish.md) — one installer and one portable per platform, two installers on Windows (the `-setup.exe` and the `.msi`) — into `artifacts/`.

2\. **Generate the release text** — from the repository root, run:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File build\gen-release-notes.ps1
```

It reads `AppVersion` from `Directory.Build.props`, fills the `{version}` placeholders in the template, writes `artifacts/release-notes.md`, **copies the notes to the clipboard**, and prints the tag and title to paste:

```
Wrote artifacts/release-notes.md  (copied to clipboard)
Tag:   v{version}
Title: Data Organizer {version}
```

3\. Open **Releases → Create a new release** (`https://github.com/alexeyfala/DataOrganizer/releases/new`).

4\. **Choose a tag** → type the printed tag (`v{version}`) → **Create new tag on publish**. Target: `master`.

5\. **Release title:** the printed title (`Data Organizer {version}`).

6\. Click **Generate release notes** first: GitHub fills **What's Changed** from the pull requests merged since the previous tag — their titles become the changelog — with the contributors and a Full Changelog link.

7\. **Paste the clipboard** (the rendered notes) at the top of the description, above the generated section, and replace the highlights comment with 2–4 plain-language highlights.

8\. **Attach binaries:** drag the files from `artifacts/` into the assets area — but not `LICENSE`, `NOTICE` or `THIRD-PARTY-NOTICES.txt`, which ship in the repo and in each artifact, nor the scratch file `release-notes.md`.

9\. **Release label:** **Pre-release** while the project is early; switch to **Latest** once a build is production-ready.

10\. **Save draft** to keep editing (invisible to the public, no tag created yet), or **Publish release** to go live (creates the tag `v{version}`).

---

## Notes template

Change the wording in [release-notes.template.md](release-notes.template.md). Keep its `{version}` tokens: the
generator fills them from `Directory.Build.props`, so versions are never written by hand.
