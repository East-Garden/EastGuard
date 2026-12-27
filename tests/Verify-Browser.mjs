import assert from "node:assert/strict";
import { dotnet } from "../artifacts/checker/wwwroot/_framework/dotnet.js";

const runtime = await dotnet.create();
const assembly = await runtime.getAssemblyExports("EastGuard.Browser.dll");

function analyze(source, name = "") {
    return JSON.parse(assembly.EastGuard.Browser.Program.Analyze(source, name));
}

// Exercise the trimmed runtime, the embedded catalog and the JSON boundary.
const source = "if (ready) return;\n\nif (!ready) return;";
const repeated = analyze(source);
assert.equal(repeated.score, 90);
assert.equal(repeated.scored.length, 10);
assert.ok(repeated.scored.includes("FL-02"));
assert.ok(!repeated.reviews.includes("STR-08"));
const violations = repeated.findings.filter(item => item.kind === "violation");
assert.deepEqual(violations.map(item => item.rule), ["FL-02", "FL-02"]);

const nested = analyze("// 🌿\r\nSend(Load());");
assert.equal(nested.score, 100);
const call = nested.findings.find(item => item.rule === "MET-04");
assert.equal(call.kind, "review");
assert.equal(call.start, 12);
assert.equal(call.length, 4);

const named = analyze("class Sample { }", "Other.cs");
assert.ok(named.reviews.includes("STR-08"));
assert.ok(named.findings.some(item => item.rule === "STR-08"));
assert.equal(analyze("class Sample { }", "Sample.g.cs").score, null);
assert.equal(analyze(" ".repeat(100_001)).score, null);
const invalid = analyze("class {");
assert.equal(invalid.score, null);
assert.match(invalid.issue, /EastGuard readability score/);
assert.equal(invalid.findings[0].kind, "error");
console.log("EastGuard browser checks passed.");
