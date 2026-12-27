# UX review

These full-page captures show the integrated release using synthetic accounts in an isolated database. The test creates the Trail distances course and a learner who passes its quiz on the second attempt. The release is split into seven reviews. Review and merge the branches in order, retargeting the next branch to main after the previous one merges. Keep the original commits when merging to preserve the stacked diffs.

| Review | Screens | Try it |
| --- | --- | --- |
| Navigation | [Desktop](library.png) · [Dark theme](dark.png) | Switch the theme and refresh. Use Tab to reach the skip link and controls. |
| My learning | [Desktop](dashboard.png) · [Phone](dashboard-mobile.png) | Save a course, set a one-day goal, finish a lesson and continue the quiz. |
| Lesson player | [Notes](lesson.png) · [Certificate](certificate.png) | Save private notes, retry the quiz and download the PDF. Open the verification URL signed out. |
| Course editor | [Builder](builder.png) | Reload an unfinished draft, restore it, preview lessons and submit a revision. |
| Review queue | [Administration](admin.png) | Return a course with feedback, then publish the corrected version. |
| Class updates | [Inbox](inbox.png) | Ask a question from an enrolled account, answer as staff and mark the reply as read. |
| Release | [Design system](../../DESIGN.md) · [Tests](../../tests/platform.cjs) | Check concise labels, sharing notices, progress and confirmation dialogs. |

## Verification

- Published the .NET 10 application and ran migrations against PostgreSQL. Tested an empty database and an existing course catalog.
- Ran the Chromium workflow with separate admin, teacher and student contexts. Covered anonymous access, forgery protection, role changes, course authoring, draft recovery, preview, PDF resource access, review feedback, publishing, saves, calendar download, goals, personal notes, discussions, quiz tampering and retries, review submission, version replacement, reordering, account suspension, profile updates and password changes.
- Checked five dashboard widths from 320 to 1440 pixels. Confirmed theme persistence, certificate ownership, signed-out verification and PDF contents. Tested a PostgreSQL archive restore in a separate database.
- NuGet reported no known vulnerable packages in the resolved dependency graph at audit time. External mail, Google login, calendar client import and cross-browser operation still require separate verification. No delivery to external email addresses is part of this workflow.
