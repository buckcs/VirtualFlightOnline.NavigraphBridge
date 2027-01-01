# GitHub Actions setup — v1.3.8 baseline

This package is the known-working **v1.3.8** project with a GitHub Actions workflow added. It does not contain the v1.3.9 parser changes.

## 1. Create an empty GitHub repository

1. Sign in at https://github.com/ and choose **New repository**.
2. Name it `VirtualFlightOnline.NavigraphBridge`.
3. Choose **Private**.
4. Leave the options to add a README, `.gitignore` and licence unchecked. The project already has its own files.
5. Create the repository.

## 2. Clone it with GitHub Desktop

1. Open GitHub Desktop and sign in.
2. Choose **File → Clone repository**.
3. Select the new `VirtualFlightOnline.NavigraphBridge` repository and choose a local folder.
4. Click **Clone**.
5. In GitHub Desktop, choose **Repository → Show in Explorer**. Keep this empty repository folder open.

## 3. Copy the project into the repository

1. Extract the complete contents of this ZIP to a temporary folder.
2. Select **everything inside** the extracted folder, including the `.github` folder and `SETUP-GITHUB-ACTIONS.md`.
3. Copy those items directly into the empty repository folder opened in step 2.
4. The repository folder should now contain `VirtualFlightOnline.NavigraphBridge.vbproj`, `README.md`, `appsettings.json`, `Program.vb`, the `Models` and `Services` folders, and the `.github` folder. The `.github` folder must be directly inside the repository folder, with the workflow at `.github/workflows/build-and-publish.yml`.

Do not copy an enclosing project folder into the repository. Do not put `.github` inside `Models`, `Services` or another project folder.

## 4. Commit and push

1. Return to GitHub Desktop. The copied files should appear under **Changes**.
2. In the Summary box, enter `Add v1.3.8 baseline and GitHub Actions workflow`.
3. Click **Commit to main**.
4. Click **Push origin**.

## 5. Check the build

1. Open the repository on GitHub in your browser.
2. Select the **Actions** tab.
3. Open the workflow run named **Build VirtualFlightOnline Navigraph Bridge**.
4. Wait for the jobs to finish. Check that restore, build and publish all succeed.
5. If successful, download `VirtualFlightOnline-NavigraphBridge-v1.3.8-win-x64` from the run's **Artifacts** section. The artifact is retained for 14 days.

The workflow uses a Windows GitHub-hosted runner and installs the .NET 10 SDK. No GitHub secrets or paid services are required for this workflow; usage is subject to GitHub's current account limits.

## 6. Later: move to v1.3.9

Do not do this until the v1.3.8 workflow succeeds. Keep the v1.3.8 commit as the known-good baseline. We can then replace the project files with the v1.3.9 files while keeping `.github/workflows/build-and-publish.yml` in place. Commit and push that as a separate update so GitHub builds v1.3.9 using the same workflow.
