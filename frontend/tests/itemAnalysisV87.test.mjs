import assert from "node:assert/strict";
import { test } from "node:test";
import { parseReview, reviewState } from "../src/modules/inventory/screens/ItemAnalysis/model/review.js";
test("legacy decisions remain accepted", () => assert.equal(reviewState(parseReview("old note"), "review", false), "accepted"));
test("structured decisions retain follow-up", () => {
  for (const kind of ["wrong", "missing", "location", "other"]) assert.equal(reviewState(parseReview(`[V87:${kind}]`), "review", false), "followup");
  assert.equal(reviewState(parseReview("[V87:pending]"), "review", false), "pending");
  assert.equal(reviewState(parseReview("[V87:valid] reason"), "review", false), "accepted");
  assert.equal(reviewState(parseReview("[V87:valid] reason"), "review", true), "review");
});
