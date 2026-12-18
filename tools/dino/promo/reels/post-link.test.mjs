// Slice 671 E3: a reel pack's caption holds the pack's own link and never says "link in bio" while the end card says "description".
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
const PACKS = join(HERE, '..', '..', '..', '..', 'docs', 'marketing', 'packs');
const END_CARD = join(HERE, 'compositions', 'end.html');
const LINK_BASE = 'https://go.elinsoft.co.uk/dino/';
const LINK_IN_BIO = /link\s+in\s+(the\s+)?bio/i;

const text = (file) => readFileSync(file, 'utf8').replaceAll('\r\n', '\n');

// The caption block: from its "## Caption" heading to the next "## " heading.
export function captionBlock(post) {
  const m = post.match(/^## Caption[^\n]*\n([\s\S]*?)(?=^## |(?![\s\S]))/m);
  return m ? m[1] : null;
}

export function captionProblems(folder, post, endCardSaysDescription) {
  const caption = captionBlock(post);
  if (caption === null) return [`${folder}: post.md has no "## Caption" block`];
  const problems = [];
  if (!caption.includes(LINK_BASE + folder)) problems.push(`${folder}: the caption lacks ${LINK_BASE}${folder}`);
  if (endCardSaysDescription && LINK_IN_BIO.test(caption)) problems.push(`${folder}: the caption says "link in bio" but the end card says "description"`);
  return problems;
}

const endCardSaysDescription = /in the description/i.test(text(END_CARD));
const reelPacks = existsSync(PACKS) ? readdirSync(PACKS).filter((d) => d.startsWith('reel-') && existsSync(join(PACKS, d, 'post.md'))) : [];

test('captionProblems flags a missing link and "Link in bio" (fails on the old post.md)', () => {
  const old = '## Caption (Reels / TikTok)\n\nText. Link in bio.\n\n#Tag\n\n## Known gaps\n\n- x\n';
  assert.equal(captionProblems('reel-x', old, true).length, 2);
  const fresh = `## Caption\n\nText.\n\nGet Dino Reader: ${LINK_BASE}reel-x\n\n#Tag\n\n## Known gaps\n\nlink in bio here is outside the caption\n`;
  assert.deepEqual(captionProblems('reel-x', fresh, true), []);
});

test('the end card says "in the description" (the words the caption must match)', () => {
  assert.ok(endCardSaysDescription);
});

test('there is at least one reel pack to check', () => {
  assert.ok(reelPacks.length > 0);
});

for (const folder of reelPacks) {
  test(`${folder}/post.md caption holds the pack's link and matches the end card`, () => {
    assert.deepEqual(captionProblems(folder, text(join(PACKS, folder, 'post.md')), endCardSaysDescription), []);
  });
}
