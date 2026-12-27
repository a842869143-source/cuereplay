'use strict';

// Optional browser checks. Supply Playwright and a local browser, e.g. BROWSER_CHANNEL=msedge.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {pathToFileURL} = require('node:url');
const {chromium} = require('playwright');
const out = path.resolve(__dirname, '../build/web');
fs.mkdirSync(out, {recursive:true});
let base = process.argv[2] || pathToFileURL(path.resolve(__dirname, '../build/CueReplay-Practice.html')).href;
const problems = [];
async function check() {
  const browser = await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome', headless:true});
  try {
    const page = await browser.newPage({viewport:{width:1440, height:960}, reducedMotion:'reduce', colorScheme:'light'});
    page.on('pageerror', e => problems.push(e.message));
    page.on('console', m => { if (m.type() === 'error') problems.push(m.text()); });
    page.on('request', r => {
      if (r.url().startsWith('data:')) return;
      if (!r.url().startsWith(new URL('.', base).href) || r.method() !== 'GET') problems.push(r.url());
      if (base.startsWith('file:') && r.resourceType() !== 'document') problems.push('Unexpected resource');
    });
    await page.addInitScript(() => {
      // Fake speech and clipboard. Nothing in these tests speaks to user devices.
      Object.defineProperty(navigator, 'clipboard', {value:{
        writeText:async t => {
          if (window.noCopy) throw new Error('denied');
          window.copied = t;
        }
      }});
      Object.defineProperty(window,'speechSynthesis', {value:{
        getVoices:() => [{lang:'zh-CN',localService:false}, {lang:'en-US',localService:true}],
        speak:u => { window.spoken = [u.text, u.voice.localService]; },
        cancel:() => { window.cancelled = true; },
      }});
      Object.defineProperty(window, 'SpeechSynthesisUtterance', {value:class {constructor(t){ this.text=t; }}});
    });
    const at = selector => page.locator(selector);
    const click = id => at('#'+id).click();
    const snap = name => page.screenshot({path:path.join(out, name+'.png')});
    const widths = [1440,1280,1121,1120,1081,1024,961,960,901,900,820,768,691,690,575,420,396,390,360,351,320];
    const layout = async (w,h) => {
      await page.setViewportSize({width:w,height:h});
      assert(await page.evaluate(() => {
        const lead = document.querySelector('.lead').getBoundingClientRect();
        const buttons = [...document.querySelectorAll('.actions > *')];
        return buttons.length === 2 && buttons[0].offsetTop === buttons[1].offsetTop &&
          document.documentElement.scrollWidth <= innerWidth &&
          buttons.every(button => {
            const b = button.getBoundingClientRect();
            const icon = button.querySelector('svg').getBoundingClientRect();
            const label = button.querySelector('span').getBoundingClientRect();
            return b.left >= lead.left + 8 && b.right <= lead.right - 8 && b.bottom < lead.bottom &&
              icon.left >= b.left + 7 && label.right <= b.right - 7 && button.scrollWidth <= button.clientWidth;
          });
      }), 'Overflow or clipped hero actions at '+w);
    };
    await page.goto(base + '?lang=zh',{waitUntil:'load'});
    assert.equal(await at('html').getAttribute('lang'), 'zh-CN');
    const distinctGlyphs = await page.evaluate(async () => {
      await document.fonts.ready;
      const canvas = document.createElement('canvas');
      canvas.width = canvas.height = 64;
      const ctx = canvas.getContext('2d');
      ctx.font = '40px ' + getComputedStyle(document.querySelector('h1')).fontFamily;
      const sample = text => {
        ctx.clearRect(0,0,64,64);
        ctx.fillText(text,4,46);
        return canvas.toDataURL();
      };
      return new Set(['中','文','听','招'].map(sample)).size;
    });
    assert.equal(distinctGlyphs,4,'Test browser needs a local Chinese font to render the Chinese UI');
    assert(await page.evaluate(() => [...document.images].every(im => im.naturalWidth > 0)));
    assert.equal(await at('button.still').count(), 3);
    const example = await at('#line').inputValue();
    assert.match(example,/白箭头/);
    const artwork = () => at('.lead').evaluate(el => {
      const css = getComputedStyle(el, '::before').backgroundImage;
      return /url\("([^"]+)"\)/.exec(css)?.[1];
    });
    const daylight = await artwork();
    assert(daylight);
    assert.equal(await at('html').getAttribute('data-theme'),'light');
    assert(await page.evaluate(() => document.fonts.check('800 60px Outfit')));
    await snap('desktop-zh');
    await page.emulateMedia({colorScheme:'dark'});
    await at('html[data-theme=dark]').waitFor({timeout:3000});
    assert.notEqual(daylight,await artwork());
    await snap('dark-zh');
    await click('theme');
    assert.equal(await at('html').getAttribute('data-theme'),'light');
    assert.equal(daylight,await artwork());
    await click('launch');
    assert(await at('#start').isVisible());
    await page.keyboard.press('Escape');
    assert(await at('#film').isVisible());
    await page.evaluate(() => window.scrollTo(0,0));
    await click('latin');
    const chinese = await page.evaluate(() => window.copied);
    assert(/^[ -~]+$/.test(chinese) && chinese.includes('Simplified Chinese'));
    await at('.still').nth(1).click();
    assert.equal(await at('.still:visible').count(),1);
    await page.keyboard.press('Escape');
    await click('listen');
    await page.waitForFunction(() => document.querySelector('#notice').textContent.includes('没有可用'));
    assert.equal(await page.evaluate(() => window.spoken),undefined);
    await click('language');
    assert.equal(await at('html').getAttribute('lang'),'en');
    assert.match(await at('#more').getAttribute('href'), /guide\.md$/);
    if (!base.startsWith('file:')) assert.equal(new URL(page.url()).searchParams.get('lang'),'en');
    await page.evaluate(() => window.scrollTo(0,0));
    await snap('desktop-en');
    await at('#line').fill('Private answer <tag>');
    await at('#line').press('Enter');
    assert.deepEqual(await page.evaluate(() => window.spoken),['Private answer <tag>',true]);
    await click('listen');
    assert(await page.evaluate(() => window.cancelled));
    await click('question');
    const prompt = await page.evaluate(() => window.copied);
    assert(prompt.includes('CueReplay') && !prompt.includes('Private'));
    await page.evaluate(() => {window.noCopy = true;});
    await click('question');
    assert.equal(await at('#fallback').inputValue(),prompt);
    assert(await at('#fallback').isVisible());
    await click('reset');
    await click('fly');
    await click('start');
    await page.waitForTimeout(3200);
    await snap('gate');
    await at('#film').waitFor({state:'visible',timeout:8000});
    assert.equal(await at('#practice').textContent(),'Gate missed');
    assert(await page.evaluate(() => [...document.querySelectorAll('.still img')].every(im => im.src.startsWith('data:image/jpeg'))));
    await snap('miss');
    await click('fly');
    await page.keyboard.down('ArrowLeft');
    await page.waitForTimeout(1550);
    await page.keyboard.up('ArrowLeft');
    await at('#film').waitFor({state:'visible',timeout:8000});
    assert.equal(await at('#practice').textContent(),'Gate cleared');
    await snap('pass');
    // Local flight results are not addressable as public sample frames.
    await at('.still').nth(2).click();
    assert(!new URL(page.url()).searchParams.has('frame'));
    await page.keyboard.press('Escape');
    await click('language');
    await click('reset');
    assert.equal(await at('#line').inputValue(),example);
    for (const width of widths) await layout(width,844);
    await layout(390,844);
    await page.evaluate(() => window.scrollTo(0,0));
    await snap('mobile-zh');
    await click('fly');
    await snap('mobile-run');
    await click('start');
    const box = await at('#game').boundingBox();
    await page.mouse.click(box.x+box.width*.3,box.y+box.height*.7);
    await at('#film').waitFor({state:'visible',timeout:9000});
    assert.equal(await at('#practice').textContent(),'成功穿过门环');
    await click('fly'); await click('start');
    await page.keyboard.press('Escape');
    assert(await at('#film').isVisible());
    await click('language');
    await click('reset');
    await page.evaluate(() => window.scrollTo(0,0));
    await snap('mobile-en');
    await click('theme');
    await snap('dark-mobile-en');
    for (const width of widths) await layout(width,844);
    await layout(320,640);
    // The three README links open a built-in scene without starting a run or speech.
    for (const [i,letter] of ['A','B','C'].entries()) {
      const language = i === 1 ? 'zh' : 'en';
      await page.goto(base+'?lang='+language+'&frame='+letter,{waitUntil:'load'});
      const active = at('.still[aria-pressed=true]');
      assert.equal(await at('.still:visible').count(),1);
      assert.equal(await active.locator('b').innerText(),letter);
      assert.equal(await at('.choices [aria-pressed=true]').innerText(),letter);
      assert.equal(await at('#field').isVisible(),false);
      assert.equal(await page.evaluate(() => window.spoken),undefined);
      assert(await at('#compare').isVisible());
      if (i === 1) await snap('linked-frame-zh');
      await page.keyboard.press('ArrowRight');
      const next = ['B','C','A'][i];
      assert.equal(await active.locator('b').innerText(),next);
      if (!base.startsWith('file:')) assert.equal(new URL(page.url()).searchParams.get('frame'),next);
      await page.keyboard.press('ArrowLeft');
      assert.equal(await active.locator('b').innerText(),letter);
      await at('.choices button').nth(2).click();
      assert.equal(await active.locator('b').innerText(),'C');
      await at('#line').fill('local hint');
      await at('#line').press('ArrowLeft');
      assert.equal(await active.locator('b').innerText(),'C');
      assert(!new URL(page.url()).search.includes('local'));
      if (i === 1) await click('overview');
      else await page.keyboard.press('Escape');
      assert.equal(await at('.still:visible').count(),3);
      if (!base.startsWith('file:')) assert(!new URL(page.url()).searchParams.has('frame'));
    }
    await page.goto(base+'?lang=zh&play=1',{waitUntil:'load'});
    assert(await at('#start').isVisible());
    assert.equal(await page.evaluate(() => document.activeElement.id),'start');
    assert.equal(await page.evaluate(() => window.spoken),undefined);
    await page.keyboard.press('Escape');
    assert(await at('#film').isVisible());
    if (!base.startsWith('file:')) assert(!new URL(page.url()).searchParams.has('play'));
    await page.goto(base+'?lang=en&frame=unknown',{waitUntil:'load'});
    assert.equal(await at('.still:visible').count(),3);
    assert.deepEqual(problems,[]);
    console.log('PASS practice page, offline policy, locales, day/dusk themes, responsive actions, local-only speech selection, copy fallback, keyboard, pointer, miss, clear, retry, cancel, linked frames, flight entry');
  } finally { await browser.close(); }
}
async function main() {
  if (base !== '--site') return check();
  const server = require('node:http').createServer((req,res) => {
    const file = new URL(req.url,'http://localhost').pathname.slice(1) || 'index.html';
    const mime = {html:'text/html',css:'text/css',js:'text/javascript',jpg:'image/jpeg',png:'image/png',webp:'image/webp',woff2:'font/woff2'};
    if (!/^(index\.html|play\.(js|css)|type\/outfit-latin\.woff2|art\/(Logo\.png|canyon\.jpg|f(0|7|12)\.jpg|horizon-(day|dusk)\.webp))$/.test(file)) {
      res.writeHead(404); res.end(); return;
    }
    res.setHeader('Content-Type',mime[file.split('.').pop()]);
    res.end(fs.readFileSync(path.resolve(__dirname,'../docs',file)));
  });
  await new Promise(resolve => server.listen(0,'127.0.0.1',resolve));
  base = 'http://127.0.0.1:' + server.address().port + '/';
  try { await check(); } finally { server.close(); }
}
main().catch(e => {console.error(e.message, problems); process.exitCode = 1; });
