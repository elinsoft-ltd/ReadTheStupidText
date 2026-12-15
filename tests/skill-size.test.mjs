// Slice 595 item 22: a repo skill is loaded whole into context, so its size has a cap.
import test from 'node:test'
import assert from 'node:assert/strict'
import { existsSync, readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const skillsDir = fileURLToPath(new URL('../.claude/skills/', import.meta.url))
const DEFAULT_CAP = 20 * 1024
// A skill already over the default keeps its size of 2026-12-14 as its cap. Only ever lower it.
const CAPS = { 'create-dino-story': 74 * 1024 }

const skillFile = (name) => join(skillsDir, name, 'SKILL.md')
// Counted with LF endings, so a Windows checkout and the Linux runner agree.
const skillBytes = (name) => Buffer.byteLength(readFileSync(skillFile(name), 'utf8').replaceAll('\r\n', '\n'))

const skills = readdirSync(skillsDir).filter((name) => existsSync(skillFile(name)))

test('the repo has skills to measure', () => {
  assert.ok(skills.length > 0, `no SKILL.md under ${skillsDir}`)
})

test('every capped skill still exists', () => {
  assert.deepEqual(Object.keys(CAPS).filter((name) => !skills.includes(name)), [])
})

for (const name of skills) {
  test(`${name}/SKILL.md stays under its size cap`, () => {
    const cap = CAPS[name] ?? DEFAULT_CAP
    const bytes = skillBytes(name)
    assert.ok(bytes <= cap, `${name}/SKILL.md is ${bytes} bytes, cap ${cap}: move detail to a file the skill points at`)
  })
}
