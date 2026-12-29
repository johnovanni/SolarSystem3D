# Signing the Mac's app

A Mac opens a downloaded app without a warning only if the app is signed with a certificate from Apple and Apple has checked it ("notarized" it). `.github/workflows/release.yml` does both,
with five secrets that only the owner of the Apple account can make. This page says how. It is done once, and again when the certificate expires: Keychain Access shows the date.

**Never put a password, a certificate or a key into this repository, a chat or an e-mail.** They go from the Mac straight into GitHub's page for secrets, where nobody can read them again.

## 1. Join Apple's program

Join the [Apple Developer Program](https://developer.apple.com/programs/enroll/) as an individual. Apple asks for a fee every year and may take a day or two to answer.
The name of the account is what a Mac shows as the maker of the app.

## 2. The certificate

On the Mac:

1. Open **Keychain Access** (press Command+Space, type its name, press Return). In its menu choose **Certificate Assistant**, **Request a Certificate From a Certificate Authority**. Enter your e-mail address and a name, leave the address of the
   authority empty, choose **Saved to disk**, and continue.
2. On [developer.apple.com](https://developer.apple.com/account/resources/certificates/list), under **Certificates**, press **+**. Choose **Developer ID**, then **Developer ID Application** (not "Installer"),
   and give it the file from step 1. If the page asks for the intermediary, choose **G2 Sub-CA**: certificates from the previous one end on February 1, 2027.
3. Download the certificate and double-click it. In Keychain Access it is now under **My Certificates**, with a small arrow that shows its private key. If it is called "not trusted", download
   "Developer ID - G2" from [Apple's list](https://www.apple.com/certificateauthority/) and double-click that too.
   If it is under **System** and not under **My Certificates**, it is in a different keychain from its private key. In the Terminal,
   `security import ~/Downloads/developerID_application.cer -k ~/Library/Keychains/login.keychain-db` puts a copy beside the key; then look under **login**, **My Certificates**.
4. Click it with the right button and choose **Export**. Save it as `certificate.p12`, with a new, long password that you use for nothing else. That file is the certificate together with its private key.

## 3. The key for Apple's check

1. On [App Store Connect](https://appstoreconnect.apple.com), open **Users and Access**, then the tab **Integrations**, then **App Store Connect API** and **Team Keys**.
   The first time there is a button **Request Access**: press it, read and accept the terms, and submit. Apple decides about each request, so do this early.
2. Make a key (**Generate API Key**). Name it, for example, `notarization`, and give it the role **Developer**.
3. Download it: a file `AuthKey_....p8`. **It can be downloaded only once.** The page also shows the **Key ID** and, above the list, the **Issuer ID**.

An individual key will not do: Apple's tool for the check takes only team keys.

## 4. Into GitHub

On GitHub open the repository's **Settings**, **Environments**, **release**, and add these under **Environment secrets**:

| Name | What it is |
|---|---|
| `MAC_CERTIFICATE` | `certificate.p12` as text. In the Mac's Terminal, `base64 -i certificate.p12 \| pbcopy` puts it on the clipboard |
| `MAC_CERTIFICATE_PASSWORD` | The password from step 2.4 |
| `APPLE_API_KEY` | All of the text in the file `AuthKey_....p8`. In the Terminal, `pbcopy < AuthKey_....p8` puts it on the clipboard |
| `APPLE_API_KEY_ID` | The Key ID |
| `APPLE_API_ISSUER` | The Issuer ID |

Then keep `certificate.p12` and the `.p8` file in a safe place that is not on the internet, and delete them from the Downloads folder.

## 5. Try it

On GitHub, under **Actions**, **Release**, press **Run workflow**. That builds and signs both apps and publishes nothing. The step "Sign, have it checked, and zip" of the job `mac` should say
`Apple's check: Accepted`. The app is in the run's artifact `SolarSystem3D-mac`.

Without the secrets such a run signs the Mac's app for a try only and says so. A release stops instead.

## If something goes wrong

- **A key or the certificate got into the wrong hands:** revoke it at once, on the same page where it was made, and make a new one. Apps that are out already go on working if only the key is revoked.
  Ask before you revoke the certificate: apps signed with it may stop opening.
- **The certificate has expired:** apps that were signed before go on working. Make a new one for the next release.
- **"Invalid" instead of "Accepted":** the log below it names each file and what Apple found.

How the app is put together for this is said in [`tools/pack-mac.py`](../tools/pack-mac.py), and how it is signed in [`packaging/mac/sign.sh`](../packaging/mac/sign.sh).
