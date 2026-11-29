# Encrypted blob formats

The layout of everything `EncryptionService` writes, and the rule that keeps it readable, for whoever edits
the encryption stack. The user-facing security statement is [SECURITY.md](../../.github/SECURITY.md).

## The rule

The first byte of every blob is its format version. **Any change to a field layout, to a key
derivation, to the composition of the associated data or to the numbering of `ContentPurpose`
requires a new version byte.** A version byte, once used, is never reused for a different layout.

The application reads only the current version of each format. A blob marked with any other version
is refused before a key is derived, and no reader for a retired version exists — encrypted data from
an older build of the application cannot be opened.

It was broken once: commit `ff35173` gave format `0x01` a six-byte header and every format associated
data under the same version byte, and older blobs stopped opening without a word from the build.

## Taken version bytes

| Version | Secret | Written by | Where it lives |
|---|---|---|---|
| `0x01` | Password | `Encrypt` | `FolderModel.EncryptedDek`, the `History.key` file of the clipboard history |
| `0x02` | Data encryption key | `EncryptWithDek` | `FileModel.Contents`, the notes of files and folders, the `History.bin` journal |
| `0x03` | Session secret | `EncryptWithSessionId` | Memory only: the wrappers `SessionKeyStore` holds |

Next free byte: `0x04`.

## Common layout

    [version:1][header][salt][check][nonce][ciphertext+tag]

Every field but the version and the nonce is present only in the formats that need it; a field of
size zero is absent rather than empty, so offsets shift accordingly (`BlobFormat`).

The cipher is XChaCha20-Poly1305 as libsodium implements it, through NSec: a nonce of 24 bytes and a
tag of 16 bytes appended to the ciphertext.

### Associated data

    [label:20]["DataOrganizer.Aad.v1"][purpose:1][version:1][header][salt][check]

The label and the purpose byte come from `ContentIdentity`; the rest is the prefix of the blob up to
the nonce. The nonce itself stays out — the algorithm authenticates it on its own. Nothing ties a
ciphertext to the record holding it: `ContentIdentity` carries the purpose and nothing else, because
an import renumbers every object. The limitation is recorded in `SECURITY.md`.

`ContentPurpose` values are part of the authenticated data, so their numbering is as binding as the
version byte:

| Value | Purpose |
|---|---|
| 1 | Contents of a file |
| 2 | Note of a file or of a folder |
| 3 | Data encryption key of a password keeper |
| 4 | Data encryption key of the clipboard history |
| 5 | Journal of the clipboard history |

Next free value: 6.

## `0x01` — password

    [version:1][header:6][salt:16][check:16][nonce:24][ciphertext:32][tag:16]   = 111 bytes

The plaintext is always a single 32-byte key, therefore the blob has exactly one valid length.

The header records the cost the derivation ran with, so raising the cost of new blobs leaves the
existing ones readable:

    [memory:4 little-endian, kibibytes][passes:1][parallelism:1]

Argon2id derives 48 bytes from the password and the salt: the first 32 become the AEAD key, the last
16 become the check value stored in the blob. The check value is compared in fixed time before the
ciphertext is touched, which is what tells a wrong password from damaged data. Bounds accepted when
reading the header live in `Argon2Settings`; new blobs are written with the moderate level of
libsodium (256 MiB, 3 passes, 1 lane).

The password reaching the derivation is **normalized to NFC and encoded as UTF-8**
(`PinnedSecret.ToUtf8Buffer`): macOS tends to hand over the decomposed spelling and Windows the composed
one, so without it a database moved between them would refuse a correct password. Normalization is part
of the format: a reader that skips it opens nothing written with a password outside ASCII.

It was added on 2026-09-19 **without a new version byte**, against the rule — the owner's decision while
there was no release and no database outside the development machine. An older blob still opens when its
password was ASCII, which normalization leaves as is. This is the one recorded exception, not a precedent:
after a release the same change takes a new byte.

## `0x02` — data encryption key

    [version:1][nonce:24][ciphertext:n][tag:16]

The secret is the key itself, so there is no header, no salt and nothing to prove: the tag is the
only verdict. The plaintext may be of any size, and this is the only format that carries content
rather than key material.

## `0x03` — session secret

    [version:1][salt:16][nonce:24][ciphertext:32][tag:16]                       = 89 bytes

The plaintext is always a single 32-byte key. HKDF-SHA256 derives the AEAD key from the session
secret, the per-blob salt and the fixed info label `DataOrganizer.SessionDek.v1`; a memory-hard
derivation would buy nothing here, as the session secret is high-entropy random material. There is
no check value: a secret of the running session is never the wrong one.

Blobs of this format never reach the disk — they exist while the process holds unlocked keys.

## What the build enforces

- `EnsureLayout` refuses a blob that is too short, that opens with a foreign version byte, or whose
  length does not fit the fixed plaintext size of its format.
- `BlobScheme` carries the format together with the derivation that opens it, so a format cannot be
  read with the derivation of another.
- `Encrypt_Keeps_A_Distinct_Layout_Per_Path` pins the version byte and the exact length of all three formats.
- `EncryptionFormatCompatibilityTests` opens a blob of every format and the associated data of every
  purpose, all recorded by an earlier build. Unlike a round trip, these bytes do not follow an edit of
  the layout, so a change that breaks the rule cannot stay green by editing its test too. The same
  fixture flips a bit in every region of every format, so no field goes unauthenticated.
- `Decrypt_Opens_A_Recorded_Blob_Written_With_A_Normalized_Password` pins the normalization: a blob
  recorded under the composed spelling of a password opens under the decomposed one (the other recorded
  password is ASCII, which normalization does not touch).
- `ClipboardLogFormatCompatibilityTests` opens a recorded key file and journal of the clipboard history,
  pinning the persisted JSON schema together with the two formats those files are written in.
- A format that legitimately changes takes a new version byte and a recorded blob of its own; the blobs
  already recorded stay as they are, because they are what earlier builds wrote.
