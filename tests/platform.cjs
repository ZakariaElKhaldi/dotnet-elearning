// Run against an isolated disposable database, never a shared deployment.
const { chromium } = require("playwright");
const { execFileSync } = require("node:child_process");
const assert = require("node:assert/strict");
const crypto = require("node:crypto");

const base = "http://127.0.0.1:5281";
const run = crypto.randomBytes(5).toString("hex");
const password = "Verify!" + run + "0";
const course = "Trail skills " + run;
const category = "Field " + run;
const email = name => name + run + "@example.invalid";
const click = (page, text) => page.getByText(text, { exact: true }).first().click();
const button = (page, name) => page.getByRole("button", { name, exact: true }).first().click();
const fill = (page, id, text) => page.locator("#" + id).fill(text);
const check = async (page, route, status) => {
    const response = await page.request.get(base + route, { maxRedirects: 0 });
    assert.equal(response.status(), status, route);
};
const screenshot = async (page, name) => {
    if (process.env.SHOTS) await page.screenshot({ path: process.env.SHOTS + "/" + name + ".png" });
};
const errors = [];
const pages = [];
async function account(browser, name) {
    const p = await browser.newPage({ viewport: { width: 1280, height: 840 } });
    pages.push(p);
    p.setDefaultTimeout(8000);
    p.on("pageerror", e => errors.push(e.message));
    p.on("response", res => {
        if (res.status() >= 400) errors.push(res.status() + " " + res.url());
    });
    await p.goto(base + "/Account/SignUp");
    await fill(p, "FirstName", name);
    await fill(p, "LastName", "Walker");
    await fill(p, "Email", email(name));
    await fill(p, "Password", password);
    await fill(p, "ConfirmPassword", password);
    await button(p, "Create account");
    await p.waitForURL("**/Learning");
    return p;
}

async function signIn(p, name) {
    await p.goto(base + "/Account/SignIn");
    await fill(p, "Email", email(name));
    await fill(p, "Password", password);
    await button(p, "Sign in");
    await p.waitForURL("**/Learning");
}

async function runTests(browser) {
    const admin = await account(browser, "Admin");
    await click(admin, "Profile");
    const id = (await admin.locator(".label").innerText()).match(/\d+/)[0];
    execFileSync("docker", ["exec", "elearn-check", "dotnet", "eLearning.dll", "--grant-admin", id]);
    await signIn(admin, "Admin");
    const teacher = await account(browser, "Teacher");
    const learner = await account(browser, "Student");
    await check(learner, "/Admin", 403);
    await check(learner, "/Studio", 403);
    assert.equal((await learner.request.post(base + "/Courses/Enroll/1")).status(), 400);

    await click(admin, "Admin");
    await admin.getByLabel("New category", { exact: true }).fill(category);
    await button(admin, "Add category");
    await admin.locator(".entry").filter({ hasText: email("Teacher") }).getByText("Grant teacher access").click();
    await admin.getByText(/Access updated/).waitFor();
    await signIn(teacher, "Teacher");
    await click(teacher, "Teaching");
    await click(teacher, "Create course");
    await fill(teacher, "Title", course);
    await fill(teacher, "Description", "Practice with an example.");
    await teacher.selectOption("#CategoryId", { label: category });
    await button(teacher, "Save course");
    await teacher.waitForURL("**/Studio/Build/*");
    const courseId = new URL(teacher.url()).pathname.split("/").pop();
    await check(learner, "/Courses/Details/" + courseId, 404);
    await check(admin, "/Studio/Edit/" + courseId, 404);
    await click(teacher, "Add chapter");
    await fill(teacher, "Title", "Getting started");
    await button(teacher, "Save chapter");
    await click(teacher, "Add lesson");
    await fill(teacher, "Title", "First steps");
    await fill(teacher, "Content", "Two plus two is four.");
    await button(teacher, "Save lesson");
    await click(teacher, "Add quiz");
    await fill(teacher, "Title", "Practice");
    await button(teacher, "Add question");
    for (const [index, text] of ["Two plus two?", "Three plus one?"].entries()) {
        const group = teacher.locator("fieldset").nth(index);
        await group.getByLabel("Prompt").fill(text);
        await group.getByLabel("Answer 1", { exact: true }).fill("3");
        await group.getByLabel("Answer 2", { exact: true }).fill("4");
        await group.getByLabel("Correct answer 2").check();
    }
    await button(teacher, "Save quiz");
    await click(teacher, "Edit quiz");
    await button(teacher, "Save quiz");
    await screenshot(teacher, "builder");
    await button(teacher, "Submit for review");
    await check(teacher, "/Studio/Edit/" + courseId, 404);
    await admin.goto(base + "/Admin");
    await admin.locator(".entry").filter({ hasText: course }).getByText("Publish").click();
    console.log("Passed authorization, course building, quiz editing and publication");
    await check(learner, "/Learning/Play/" + courseId, 404);
    await click(learner, "Courses");
    await screenshot(learner, "library");
    await fill(learner, "Search", course);
    await button(learner, "Search");
    await click(learner, course);
    await button(learner, "Enroll in course →");
    await learner.setViewportSize({ width: 390, height: 850 });
    await screenshot(learner, "lesson");
    assert(await learner.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    await button(learner, "Mark complete →");
    await click(learner, "My learning");
    await click(learner, "Continue →");
    await learner.locator("fieldset").first().waitFor();
    const submit = learner.locator("form[action*='Submit']");
    const token = await submit.locator("input[name=__RequestVerificationToken]").inputValue();
    const url = await submit.getAttribute("action");
    const forged = { __RequestVerificationToken: token };
    for (const radio of await learner.locator("fieldset input[type=radio]").all())
        forged[await radio.getAttribute("name")] = "9999999";
    assert.equal((await learner.request.post(base + url, { form: forged })).status(), 400);
    for (const answer of ["3", "4"]) {
        for (const group of await learner.locator("fieldset").all())
            await group.getByText(answer, { exact: true }).click();
        await button(learner, "Submit answers");
        if (answer === "3") await learner.getByText(/You scored/).waitFor();
    }
    await learner.waitForURL("**/Learning/Certificate?*");
    const cert = new URL(learner.url());
    await check(teacher, cert.pathname + cert.search, 404);
    await screenshot(learner, "certificate");
    await click(learner, "Review this course");
    await learner.locator("[name=Comment]").fill("Good practice.");
    await button(learner, "Save review");
    await learner.getByText("Review saved.").waitFor();
    await learner.goto(base + "/Courses/Details/" + courseId);
    await learner.getByText("Good practice.").waitFor();
    await admin.goto(base + "/Admin");
    await admin.locator(".entry").filter({ hasText: course }).getByText("Archive").click();
    await check(learner, "/Courses/Details/" + courseId, 404);
    await check(learner, "/Learning/Play/" + courseId, 200);
    await check(learner, "/Home/Privacy", 200);
    await admin.goto(base + "/Admin");
    const teacherRow = admin.locator(".entry").filter({ hasText: email("Teacher") });
    await teacherRow.getByText("Remove teacher access").click();
    await admin.getByText(/Access updated/).waitFor();
    await check(teacher, "/Studio", 302);
    await signIn(teacher, "Teacher");
    await check(teacher, "/Studio", 403);
    const studentRow = admin.locator(".entry").filter({ hasText: email("Student") });
    await studentRow.getByText("Suspend account").click();
    await button(admin, "Confirm");
    await admin.getByText("Account suspended.").waitFor();
    await check(learner, "/Learning", 302);
    await studentRow.getByText("Restore account").click();
    await button(admin, "Confirm");
    await admin.getByText("Account restored.").waitFor();
    await signIn(learner, "Student");
    await click(learner, "Profile");
    await fill(learner, "Bio", "Testing profile updates.");
    await button(learner, "Save profile");
    await learner.getByText("Profile saved.").waitFor();
    assert.equal(await learner.locator("#Bio").inputValue(), "Testing profile updates.");
    await click(learner, "Change password");
    await fill(learner, "CurrentPassword", password);
    await fill(learner, "NewPassword", password + "z");
    await fill(learner, "ConfirmPassword", password + "z");
    await button(learner, "Change password");
    await learner.getByText("Password changed.").waitFor();
    await button(learner, "Sign out");
    await check(learner, "/Learning", 302);
    console.log("Passed access revocation, suspension, profile editing, password change and logout");
    assert.deepEqual(errors, []);
    console.log("Passed enrollment, resume, grading, retries, certificate ownership, reviews and archival");
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROMIUM || "/usr/bin/chromium" });
    try {
        await runTests(browser);
    } catch (error) {
        console.error(errors);
        for (const page of pages) console.error(page.url(), (await page.locator("body").innerText()).slice(0, 400));
        throw error;
    } finally {
        await browser.close();
    }
})();
