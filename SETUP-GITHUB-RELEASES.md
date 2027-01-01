# GitHub Releases for VirtualFlightOnline Navigraph Bridge

This workflow keeps normal builds on pushes to `main`. When a version tag such as `v1.3.10` is pushed, it builds and publishes the self-contained Windows x64 application, creates a versioned ZIP, and creates a GitHub Release with that ZIP attached. GitHub also automatically provides source-code ZIP and tar.gz archives for the tagged source.

## Install the workflow

1. In GitHub Desktop, choose **Repository → Show in Explorer**.
2. Open the repository's `.github\workflows` folder.
3. Copy `build-and-release.yml` from this package into that folder.
4. You can then delete the old `build-and-publish.yml` file from that folder. Keeping both would run two workflows for the same push.
5. Return to GitHub Desktop. Commit the change with summary `Add versioned GitHub Releases` and push to origin.
6. Check **Actions** and confirm the normal main-branch build succeeds. This push does not create a release because it is not a version tag.

## Create a release for a new version

Only create a release after the version has been tested and you are happy to publish it.

1. In GitHub Desktop, make sure the intended release commit is committed and pushed to `main`.
2. In GitHub Desktop, select **History** and locate that exact commit.
3. Right-click the commit and choose **Create Tag** (wording may vary by GitHub Desktop version).
4. Enter a tag such as `v1.3.10` and create the tag.
5. Push the tag to GitHub. In GitHub Desktop this is normally available from **Repository → Push**, or via the tag indicator / **Push origin** prompt. If the tag is not pushed with the normal push, use **Repository → Push** and ensure the tag is selected.
6. GitHub Actions will build the tagged source and create a Release under the repository's **Releases** page. The release will contain `VirtualFlightOnline.NavigraphBridge-v1.3.10-win-x64.zip` plus GitHub's automatically generated source archives.

## Existing versions 1.3.8 and 1.3.9

This workflow only creates releases for tags pushed after it has been installed. Existing build runs and artifacts are separate from GitHub Releases.

To create historical releases for v1.3.8 and v1.3.9, first create tags on the exact corresponding commits in the repository history. Do not tag the current v1.3.9 commit as v1.3.8. The tagged commit must contain this release workflow for the automatic build-and-release process to run. Therefore, the safest approach is to create the historical Releases manually and attach the matching already-built executable ZIPs, if those artifacts are still available. Alternatively, the release workflow can be backported to each historical commit before tagging, but that is more involved.

## Notes

- Normal pushes to `main` still produce downloadable Actions artifacts, retained for 30 days.
- A pushed version tag (`v*`) creates a proper GitHub Release and a versioned executable ZIP.
- The release workflow uses the built-in GitHub CLI and `GITHUB_TOKEN`; no personal access token or secret needs to be created.
- The release ZIP contains the published application files, not the source project. GitHub separately generates source-code archives from the tagged commit.
