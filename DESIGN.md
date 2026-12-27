# eLearning design system

## Principles
Use a field guide as the model. Open with one inviting landscape, give the reader a concrete next step, then let them test an idea immediately. Save scenery for discovery pages. On forms and study screens, keep the paper, typography and controls and let the task fill the page.

- [Brilliant](https://brilliant.org/mathematics/) pairs its promise with interactive problem solving. Here every sample teaches one idea and checks it with an explained answer.
- [Duolingo's illustration guidelines](https://design.duolingo.com/illustration/duo) specify repeatable shapes and colors. Our recurring elements are the open book, rising sun, alpine ridges and clear silhouettes at three depths.
- The original mobile layout stacked a category badge, generic headline, explanatory copy and separate illustration. Combine these into one scene. Keep the next action visible before the artwork on short phones.

## Foundations
Load wwwroot/css/system.css before page CSS and use the el- classes for shared controls. The custom properties in that stylesheet are the source of truth. Scope new pages with el-page. Existing account pages have separate styles.

| Role | Value | Use |
| --- | --- | --- |
| Paper | #fffbf1 | Base surface and reversed text |
| Pine | #103f36 | Text, filled actions, footer |
| Slate | #415b54 | Body and supporting text |
| Rust | #b6401c | Emphasis and links |
| Sunrise | #ff8347 | Decorative marks only |
| Rule | #d6ded2 | Quiet section dividers |

Use local Fraunces 500 at display sizes, with italic for a single change of emphasis. Use Plus Jakarta Sans at 500 for body copy and 700 for actions. Headlines use 1.0 line height and -0.05em tracking. Body uses 1.6 and stays under 65 characters per line. Keep sentence case. Name actions by outcome.

Use 4, 8, 12, 16, 24, 32, 48, 64 and 96px spacing. Center content within 1280px with 7% side margins, reduced to 5% on phones. Use pills for actions, 20px corners for illustrated previews, and thin rules between text rows. Reserve shadows for overlays. Give controls at least 44px of hit area, keyboard focus rings and visible hover states. Respect reduced motion and keep instructions independent of color.

## Page recipes
- Home uses one H1, a solid primary action and a lighter invitation to try a lesson. Separate the navigation from the landscape with a fine rule. On phones, place the landscape below the actions with a continuous sky. Do not place live text over the mountain.
- Lesson previews show a subject illustration, a concrete title and an arrow. Open a native dialog with a labeled question, retry feedback and a next step. Never imply saved progress unless the database is connected to that activity.
- Account screens can use a 420px form column, a 40px display heading, labels above fields, inline errors and one full width primary action. Keep the home link and keyboard order predictable.
- Test at 320, 390, 768, 1024 and 1440px, keyboard only, signed in and signed out. Check zoom, long labels, contrast and asset delivery on a release build.

## Art and maintenance

The panorama is drawn from coordinates and seeded variation in `tools/landscape.py`. From the repository root, run `python3 tools/landscape.py` with Inkscape and ImageMagick installed. The script draws SVG geometry and exports a WebP for the browser. The committed export requires no build step or client-side drawing. No reference image is used. Keep the left 45% clear above the tree line for copy and the right 56% legible alone for phones.

The logo and lesson illustrations are hand-coded SVGs in `eLearning/wwwroot/images`. Use the sun disk, pine silhouettes, cream paper and warm orange details to tie new artwork together. Avoid text in art. Link the local fonts and preserve their licenses when moving them.

To reuse the system in Razor, use `el-wrap` for aligned content, `el-action` for a primary button or link, and `el-icon` for 24-unit stroke icons. Use the landing page as a reference for the native lesson dialog and FAQ disclosures. Keep page-specific rules out of system.css. Check that a new stylesheet does not inherit Bootstrap resets unintentionally.

## Platform pages

The authenticated shell lives in Views/Shared/_Layout.cshtml. It uses system.css and platform.css. The public library uses the same shell. Account forms use system.css with account.css for their narrower single-column layout. Keep the home page's introductory challenges separate from enrolled coursework.

- Library tiles reuse _Cover.cshtml. Use a 21:11 illustration with a subject and level, concise summary and one clear action.
- Learning pages use a two-column outline and activity. Below 720px the activity comes first. Show completed counts and checkmarks alongside the progress bar. Put grading feedback above the next action.
- Teaching forms group related fields and keep the chapter context in the route. Reserve destructive styling for removal and access changes. When adding an admin command, check authorization in the controller and provide an explicit form action.
- Certificates use a print layout with controls and navigation hidden. Keep long course titles and names readable at 320px.

### Research notes

[Canvas module navigation](https://community.canvaslms.com/xjnht99997/attachments/xjnht99997/k12blog-board/261/1/Modules_as_a_Binder%20revised.pdf) informed the chapter outline and previous/next controls. [Moodle course completion](https://docs.moodle.org/503/en/Course_completion) informed the combination of manual lesson completion and graded quizzes. [Udemy's course features](https://support.udemy.com/hc/en-us/sections/206457167-How-to-Get-Started-With-Udemy?type=student) informed independent access to reviews and printable certificates. The requirement to pass every quiz is a product decision for this platform.

## Interaction rules

Use the shared rail for signed-in desktop screens and labeled icons on small screens. Keep one primary action in each task area. Move occasional controls into native disclosures. Use a persistent label for every field, inline errors and a modal confirmation for destructive operations. Keep essential instructions beside the control. Reserve transient messages for results that can also be seen in the page.

The theme button persists a device preference. Use the paper, pine, surface, wash, rule and accent variables for both themes. Keep the illustrated daylight scene and printed certificate on light paper. Test keyboard navigation, reduced motion, both themes and a 320px viewport. Give every drag action a button alternative.

Further reading includes [GOV.UK interface writing](https://www.gov.uk/service-manual/design/writing-for-user-interfaces), [W3C WCAG 2.2](https://www.w3.org/WAI/standards-guidelines/wcag/new-in-22/), [Moodle course overview](https://docs.moodle.org/311/en/Course_overview), [Teachable duplication](https://support.teachable.com/en/articles/11682483-duplicate-or-delete-a-product), [Duolingo streak research](https://blog.duolingo.com/how-streaks-keep-duolingo-learners-committed-to-their-language-goals/).

## Copy and interaction review

- Start with the action or the object being edited. A heading, label and example rarely need a second instruction. Keep one clear route back to the parent page.
- Put the current course in the resume panel once. Show remaining lesson time only when it is positive. Check activity with text, numbers and a checkmark alongside color.
- Keep older attempts, weekly settings, notes and infrequent admin actions behind labeled disclosures. Leave validation, sharing scope and irreversible consequences visible when the user needs them.
- Preserve classroom privacy and certificate sharing notices. Put required units and file limits next to the field. Distinguish local drafts from submitted work.
- Use familiar words on screen. Show “In review” and “Edits requested” for the corresponding database states. Keep destructive actions separate from primary actions and include the affected object in the confirmation.
- Use the shared variables and role navigation for new pages. A bell with an accessible unread label opens the inbox. Numeric progress, controls and status must remain usable without hover. Check at 320, 390, 768, 1024 and 1440 pixels.
