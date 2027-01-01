# Updating the repository to v1.4.0

This is an incremental update to the existing v1.3.9 repository. Do not create a
new repository and do not delete the repository's `.git` folder.

## 1. Copy the application changes

1. Extract this update ZIP into a temporary folder.
2. Open GitHub Desktop and choose **Repository → Show in Explorer**.
3. Copy the contents of this update folder into the existing repository folder,
   keeping the folder structure. Allow Windows to replace existing files.
4. Do not copy or replace the `.git` folder (this update does not contain one).

The update changes `Program.vb`, `MainForm.vb`, `Services/WhazzupClient.vb`
and `README.md`.

## 2. Replace the build workflow

1. In the repository folder, open `.github\workflows`.
2. Delete the old `build-and-publish.yml` file.
3. Copy the supplied `build-and-release.yml` into that same folder.

There should be just one workflow YAML file for this project, named
`build-and-release.yml`. It retains the Node.js 24-compatible action versions
that were already tested successfully.

## 3. Commit and push the v1.4.0 changes

In GitHub Desktop, check that the changed files are listed. Use this commit
summary:

`Add v1.4.0 second-instance window activation and release workflow`

Click **Commit to main**, then **Push origin**. This push runs a normal build,
but does not create a release yet.

## 4. Create the v1.4.0 release

After the normal build succeeds and you are happy with the source:

1. In GitHub Desktop, select **Repository → Create Tag**.
2. Enter the tag name `v1.4.0`.
3. Use the current `main` commit (the v1.4.0 commit) as the target.
4. Create the tag, then select **Push origin** to push the tag to GitHub.

If your GitHub Desktop version does not offer **Create Tag**, use **Repository
→ Open in Command Prompt** and run:

```powershell
git tag v1.4.0
git push origin v1.4.0
```

Pushing the tag starts the release workflow. When it succeeds, open the
repository's **Releases** page. The release should contain
`VirtualFlightOnline.NavigraphBridge-v1.4.0-win-x64.zip`. GitHub also supplies
source-code ZIP and tar.gz downloads automatically.

Do not create or push the `v1.4.0` tag until the normal v1.4.0 build has passed
and the application has been tested. A tag identifies an exact commit and
should not be moved after publication.
