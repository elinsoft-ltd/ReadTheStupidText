// Run: node --test "tools/phone/*.test.mjs" (Slice 621 item 35: a flow naming a missing id or text fails the static check).
import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { checkFlow, parseFlow, idExists, run } from './check-flow-ids.mjs';

const CORPUS = 'AutomationId="StoryTile" new Label { AutomationId = "ShelfAudioCard-" + code } Text="Open book" Title = "Get"';

test('a text filled into a resource format string is found, an unrelated one is not (Slice 668 item 17)', () => {
  const corpus = '<data name="Sub_Save"><value>Save {0}%</value></data>';
  assert.equal(checkFlow('- assertVisible: "Save 37%"', corpus).missing.length, 0);
  assert.equal(checkFlow('- assertVisible: "Spend 37%"', corpus).missing.length, 1);
});

test('parseFlow reads id and text entries and scalar commands, never comments', () => {
  const flow = ['- assertVisible:', '    id: StoryTile', '# id: InComment', '- tapOn: "Open book"', '- tapOn:', '    text: Get'].join('\n');
  const entries = parseFlow(flow).map((e) => `${e.kind}:${e.value}`);
  assert.deepEqual(entries, ['id:StoryTile', 'text:Open book', 'text:Get']);
});

test('a flow whose ids and texts exist passes', () => {
  const flow = '- tapOn:\n    id: StoryTile\n- assertVisible: "Open book"\n- tapOn:\n    id: ShelfAudioCard-sv\n';
  assert.deepEqual(checkFlow(flow, CORPUS).missing, []);
});

test('a flow naming a missing id fails, with its line', () => {
  const { missing } = checkFlow('- tapOn:\n    id: StoryTile\n- tapOn:\n    id: SecondSoldBookRow\n', CORPUS);
  assert.deepEqual(missing.map((e) => [e.kind, e.value, e.line]), [['id', 'SecondSoldBookRow', 4]]);
});

test('a flow naming a missing text fails', () => {
  assert.equal(checkFlow('- assertVisible: "Buy the second book"\n', CORPUS).missing.length, 1);
});

test('an id is a whole word, not a part of a longer id', () => {
  assert.equal(idExists('Story', CORPUS), false);
  assert.equal(idExists('StoryTile', CORPUS), true);
});

test('review: a misspelled id whose prefix appears elsewhere is missing; built ids and prefix constants still pass', () => {
  const corpus = `${CORPUS} private const string CancelIdPrefix = "ShelfAudioCancel-"; var x = $"Row-{n}"; // the Shelf- tab`;
  assert.equal(idExists('Shelf-missingcard', corpus), false);
  assert.equal(idExists('ShelfAudioCard-sv', corpus), true);
  assert.equal(idExists('ShelfAudioCancel-es', corpus), true);
  assert.equal(idExists('Row-3', corpus), true);
});

test('review: typed inputText is never looked up as screen text', () => {
  assert.deepEqual(checkFlow('- inputText: Ashkan Sirous\n- tapOn: "Open book"\n', CORPUS).missing, []);
});

test('review: no origin/main to diff against is a one-line exit 2, not a stack trace', () => {
  const root = mkdtempSync(join(tmpdir(), 'flow-ids-nogit-'));
  try {
    const lines = [];
    assert.equal(run(['--root', root], (l) => lines.push(l)), 2);
    assert.equal(lines.length, 1);
    assert.match(lines[0], /cannot list the changed flows/);
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test('a text under notVisible, a regex, a system id and a sentinel are not looked up', () => {
  const flow = ['- assertNotVisible:', '    text: Gone words', '- assertNotVisible: Gone scalar', '- tapOn:', '    id: android:id/button2', '- tapOn:', '    text: "Get.*"', '- extendedWaitUntil:', '    visible:', '      id: PackNeverShown'].join('\n');
  const result = checkFlow(flow, CORPUS);
  assert.deepEqual(result.missing, []);
  assert.equal(result.skipped, 3);
});

test('an id under notVisible that no code defines is missing, since that check can never fail (Slice 703 C3)', () => {
  const flow = ['- assertNotVisible:', '    id: GrownUpDoneSettingsPage', '- extendedWaitUntil:', '    notVisible:', '      id: GoneNow', '    timeout: 5000', '- assertNotVisible:', '    id: StoryTile'].join('\n');
  assert.deepEqual(checkFlow(flow, CORPUS).missing.map((e) => [e.value, e.line]), [['GrownUpDoneSettingsPage', 2], ['GoneNow', 5]]);
});

test('an id removed on purpose passes under notVisible only', () => {
  assert.deepEqual(checkFlow('- assertNotVisible:\n    id: BookSheetEdit\n', CORPUS).missing, []);
  assert.deepEqual(checkFlow('- assertVisible:\n    id: BookSheetEdit\n', CORPUS).missing.map((e) => e.value), ['BookSheetEdit']);
});

test('an id built from a name prefix or a prefix constant plus a value is found, a misspelled one is not (Slice 719)', () => {
  const corpus = 'var host = new Grid { AutomationId = "FilterChip" + ChoiceId(choice) }; private const string CoverId = "NewBooksCover-"; slot.AutomationId = CoverId + index; const string Lonely = "LonelyCover-"; Log("Shelf" + name); enum StoreTag { KidsFavourite, Free }';
  assert.equal(idExists('FilterChipKidsFavourite', corpus), true);
  assert.equal(idExists('FilterChipFree', corpus), true);
  assert.equal(idExists('FilterChipKidsFavorite', corpus), false, 'a misspelled ending the code cannot add is reported (Slice 750 part F)');
  assert.equal(idExists('NewBooksCover-4', corpus), true);
  assert.equal(idExists('FilterChp', corpus), false);
  assert.equal(idExists('FilterChipkids', corpus), false, 'the added part starts a new word');
  assert.equal(idExists('LonelyCover-4', corpus), false, 'a constant nothing is added to builds no id');
  assert.equal(idExists('ShelfGone', corpus), false, 'a prefix that is not an AutomationId builds no id');
});

test('an id whose prefix is one arm of a condition is found (Slice 750 part P)', () => {
  const corpus = 'AutomationId = (panel ? "FilterPanel" : "FilterSheet") + StoreHomeText.ChoiceId(choice); enum StoreTag { KidsFavourite }';
  assert.equal(idExists('FilterSheetKidsFavourite', corpus), true);
  assert.equal(idExists('FilterPanelKidsFavourite', corpus), true);
  assert.equal(idExists('FilterSheetKidsFavorite', corpus), false);
  assert.equal(idExists('FilterOtherKidsFavourite', corpus), false);
});

test('run: an id under notVisible that only a comment or a document names is missing (Slice 719)', () => {
  const root = mkdtempSync(join(tmpdir(), 'flow-ids-absent-'));
  try {
    mkdirSync(join(root, 'src'), { recursive: true });
    writeFileSync(join(root, 'src', 'Page.cs'), '// GoneInComment went away\nnew Grid { AutomationId = "StoryTile" }; // GoneAtTheEnd\nvar url = "https://example.org"; new Grid { AutomationId = "AfterAUrl" };\n/// <summary>GoneInSummary</summary>');
    writeFileSync(join(root, 'src', 'Page.xaml'), '<Grid><!-- GoneInXaml\n went --><Label AutomationId="XamlLabel" /></Grid>');
    writeFileSync(join(root, 'src', 'CLAUDE.md'), 'GoneInDocs was removed.');
    const flow = join(root, 'flow.yaml');
    const ids = ['GoneInComment', 'GoneAtTheEnd', 'GoneInSummary', 'GoneInXaml', 'GoneInDocs', 'StoryTile', 'XamlLabel', 'AfterAUrl'];
    writeFileSync(flow, ids.map((id) => `- assertNotVisible:\n    id: ${id}\n`).join(''));
    const lines = [];
    assert.equal(run([flow, '--root', root], (line) => lines.push(line)), 1);
    assert.deepEqual(lines.flatMap((line) => line.match(/id '(\w+)'/)?.[1] ?? []), ids.slice(0, 5));
  } finally { rmSync(root, { recursive: true, force: true }); }
});

test('text matching ignores case and curly quotes', () => {
  assert.deepEqual(checkFlow('- assertVisible: "OPEN BOOK"\n- assertVisible: "Child’s shelf"\n', `${CORPUS} Child's shelf`).missing, []);
});

test('run exits 1 for a flow naming a missing id and 0 for one that exists, from a temp repo', () => {
  const root = mkdtempSync(join(tmpdir(), 'flow-ids-'));
  try {
    mkdirSync(join(root, 'src'), { recursive: true });
    mkdirSync(join(root, '.maestro', 'dino'), { recursive: true });
    writeFileSync(join(root, 'src', 'Page.cs'), 'new Grid { AutomationId = "StoryTile" };');
    const good = join(root, '.maestro', 'dino', 'good.yaml');
    const bad = join(root, '.maestro', 'dino', 'bad.yaml');
    writeFileSync(good, '- tapOn:\n    id: StoryTile\n');
    writeFileSync(bad, '- tapOn:\n    id: StoryTileTwo\n');
    const lines = [];
    assert.equal(run([good, '--root', root], (l) => lines.push(l)), 0);
    assert.equal(run([bad, '--root', root], (l) => lines.push(l)), 1);
    assert.ok(lines.some((l) => l.includes('MISSING') && l.includes('StoryTileTwo')));
  } finally { rmSync(root, { recursive: true, force: true }); }
});
