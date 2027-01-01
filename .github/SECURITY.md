# Security Policy

Data Organizer keeps password-protected, encrypted user data, so security reports are welcome and taken
seriously.

## Reporting a Vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull
requests.**

Report them privately through GitHub:

1. Open the [**Security**](https://github.com/alexeyfala/DataOrganizer/security) tab of this repository.
2. Click **Report a vulnerability**.
3. Fill in the advisory form with the details listed below.

Only the maintainer sees the report, and it stays confidential until a fix is available and an advisory is
published.

## What to Include

As much as you can of:

- A description of the vulnerability and its potential impact.
- Steps to reproduce, or a proof of concept.
- The affected version, commit, or build.
- Your operating system and .NET runtime version.
- Any suggested mitigation.

## Response

- Reports are acknowledged within 7 days.
- You will be kept informed while the issue is investigated and resolved.
- With your consent, you will be credited in the published advisory.

## Supported Versions

Security fixes go to the latest release only; please update to it before reporting an issue.

## Known Limitations

These are known and accepted; there is no need to report them.

- **Erasing is best-effort.** Overwriting a file before deleting it does not make the old bytes
  unrecoverable: SSD wear leveling, copy-on-write file systems, snapshots and shadow copies may keep them.
- **A copy of the database outlives the conversion of a folder.** Putting a folder under a password cannot
  be undone, so a full copy of the database is taken first, while the contents are still plain text. The
  copy lies next to the database and is erased when the operation ends, or at the next start after a crash;
  until then it is a plain-text snapshot, erased only as well as erasing allows.
- **SQLite rollback journal.** During a transaction the journal holds plain-text pre-images of the pages
  being replaced. `journal_mode = MEMORY` would avoid the file but corrupt the database on a crash.
- **Traces left by other applications.** A file opened externally is written decrypted into a sandbox
  folder, and closing it erases the folder, with the backup and lock files a program left there. Autosave
  and recovery copies kept elsewhere stay, and the operating system records the file name in recent items
  and jump lists. Closing ends only a program the application can find — on Windows one that holds the file
  open, such as Word. A program that read the file and let it go keeps showing the text after the file is
  erased: Notepad or an image viewer on Windows, and any program on Linux and macOS, where only the system
  opener (`xdg-open`, `open`) is started and ended.
- **Notepad texts are plain text.** Each notepad tab lies unencrypted in the `Notepad` folder of the
  application data, in a file named after the tab, written a moment after each pause in typing. Closing a tab
  erases its file, only as well as erasing allows.
- **Record names are not encrypted.** Encryption covers contents and notes; everything else is plain text in
  the database and in exported files — names and the editor state of every file opened in the built-in editor,
  protected ones included: caret position, selection bounds and scroll offset. These say less than
  the ciphertext, whose length is the exact length of the contents; the editor state only hints at how the
  text breaks into lines.
- **Encrypted values are not bound to their record.** A value is tied to the key of its protected folder and
  to its kind of field, not to the record holding it. Whoever can write to the database file can move an
  encrypted value between records of the same protected folder unnoticed, or empty it: empty contents are
  never encrypted, so a value cut to nothing reads as a file never filled in. Binding values to records would
  keep an import from renumbering records, which it has to do.
- **An export is as sensitive as the database.** It carries the same encrypted contents and wrapped key, so a
  copy outside the application lets the password be guessed offline, at the holder's pace.
- **A password change does not rotate the key.** The new password wraps the same data encryption key, so a
  surviving copy of the old wrapper — in a database backup, an export, the free pages of the database file —
  opens everything with the old password, contents written after the change included. Rotating the key would
  mean re-encrypting the whole protected folder, which the password change deliberately avoids.
- **Password strength is shown, not required.** A new password is rated as it is typed, but only its length
  is enforced, and the heuristic rating can be too kind. A password weak enough to guess offline undermines
  the scheme, whatever the key derivation costs.
- **Decrypted data in memory.** While the session is unlocked, keys and decrypted contents live in RAM and may
  reach the page or hibernation file. Auto-lock shortens that window only once a timeout is set (it is off by
  default), and it drops the keys of protected folders alone: the key of the clipboard history stays until
  the application exits.
- **Keys are pinned, not locked.** Key material sits in buffers the garbage collector never moves, so no stray
  copies are left, and each buffer is overwritten once no longer needed. The pages are not locked into memory:
  the page file, the hibernation file, a crash dump or an attached debugger can hold them as they are.
- **Decrypted contents are not overwritten.** Wiping covers key material and the buffers that carry contents
  through encryption or decryption, not what the interface shows: a note, a dataset field or a clipboard
  history entry becomes an immutable string once displayed and lives until the garbage collector takes it.
  The clipboard history holds every entry this way while the session is unlocked.
- **The password input leaves fragments.** The entered password is held in pinned memory, and every value the
  input field replaces is wiped, but some strings are out of reach: the one each keystroke event carries, the
  one the clipboard hands over on paste, and any copy the garbage collector makes while moving objects. A
  password with anything outside ASCII is also briefly a string while it is normalized, as the runtime
  normalizes only strings; both instances are wiped as soon as the bytes are out. An ASCII password never
  becomes a string.
- **A copy of protected data goes out marked, not protected.** Text copied from protected data — contents,
  dataset records and fields, notes, and the dialogs that edit them — carries the markers that ask the system
  and clipboard managers to keep it out of their history, stays out of this application's history, and is
  cleared 15 seconds later. The markers are a request: an application that ignores them reads the text like
  any other, and a reader quicker than the timeout keeps what it took. Three places copy without the markers:
  the built-in file editor, whose control offers no point to intercept a copy; the box of the content search,
  which takes over the text selected in that editor or in a note; and the console, whose output is not tied to
  protected data. What they copy can reach clipboard histories, this application's included, and stays on the
  clipboard until something replaces it.
