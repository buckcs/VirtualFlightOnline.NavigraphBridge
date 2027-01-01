# Updating the existing GitHub repository from v1.3.8 to v1.3.9

This is an incremental update package. It contains only the seven application/documentation files changed for v1.3.9, plus the GitHub Actions workflow with its artifact name updated to v1.3.9.

## Apply the update

1. In GitHub Desktop, select the existing `VirtualFlightOnline.NavigraphBridge` repository.
2. Choose **Repository → Show in Explorer**.
3. Extract this ZIP to a separate temporary folder.
4. Copy the contents of the extracted folder into the existing repository folder, keeping the folder structure. When prompted, replace existing files.
5. Do not delete or replace the repository's `.git` folder.
6. Return to GitHub Desktop. The changed files should appear under **Changes**.
7. Enter the commit summary: `Add v1.3.9 Whazzup parser improvements`.
8. Click **Commit to main**, then **Push origin**.
9. Open the repository's **Actions** tab and inspect the new run. The artifact should be named `VirtualFlightOnline-NavigraphBridge-v1.3.9-win-x64`.

## Important

- This update preserves the Node.js 24-compatible GitHub Actions versions already in use.
- It does not replace unrelated project files or the repository's Git history.
- The v1.3.9 VB.NET changes have been statically inspected and the ZIP contents checked, but have not been compiled in this environment. The GitHub Actions run is the compilation check.
