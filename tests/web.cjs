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
// --static supplies the unmodified site assets from disk at a synthetic origin.
// --site exercises a real HTTP listener. Both retain all request and CSP checks.
const servedFromDisk = base === '--static';
if (servedFromDisk) base = 'https://cuereplay.test/';
const problems = [];
async function check() {
  const browser = await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome', headless:true});
  try {
    const page = await browser.newPage({viewport:{width:1440, height:960}, reducedMotion:'reduce', colorScheme:'light'});
    if (servedFromDisk) await page.route('https://cuereplay.test/**',
      route => route.fulfill(siteAsset(route.request().url())));
    page.on('pageerror', e => problems.push(e.message));
    page.on('console', m => { if (m.type() === 'error') problems.push(m.text()); });
    page.on('request', r => {
      if (r.url().startsWith('data:')) return;
      if (!r.url().startsWith(new URL('.', base).href) || r.method() !== 'GET') problems.push('Unexpected request to ' + new URL(r.url()).origin);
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
    const widths = [1440,1280,1141,1121,1120,1081,1024,987,986,961,960,901,900,820,816,815,768,691,690,575,541,540,449,448,420,396,390,360,351,320];
    const toolbar = async (w,h,context) => {
      await page.setViewportSize({width:w,height:h});
      const issues = await page.evaluate(() => {
        const selectors = '.cap,.compare-tools,#pairs,#effects,.share,.readout,#threshold,#localDesk,.sources,.local-top,.slot,.deck button:not(#probe),.tour-tabs,.tour-tabs button,#tour-image,.inspection,#measure,#lens,.detail,.magnification,#scales,#point';
        const overflow = [...document.querySelectorAll(selectors)].filter(node => {
          const r = node.getBoundingClientRect();
          return r.width && (node.scrollWidth > node.clientWidth+1 || r.left < 0 || r.right > innerWidth+1);
        }).map(n => n.id || n.className);
        if (document.documentElement.scrollWidth > innerWidth) overflow.push('page');
        return overflow;
      });
      assert.deepEqual(issues,[],context+' controls fit at '+w+' × '+h);
    };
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
    const ids = await page.locator('[id]').evaluateAll(nodes=>nodes.map(n=>n.id));
    assert.equal(new Set(ids).size,ids.length,'HTML anchors, controls and SVG symbols have unique ids');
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
    assert(await at('#tour-image [data-panel="steps"] .zh-pic').isVisible());
    assert(await at('a.guide-example.zh-pic').isVisible());
    assert(!await at('a.guide-example.en-pic').isVisible());
    for (const lang of ['en','zh']) {
      const link = at('a.guide-example.'+lang+'-pic');
      const href = await link.getAttribute('href');
      if (base.startsWith('file:') && !base.endsWith('/docs/index.html')) {
        assert.equal(await link.getAttribute('download'),'CueReplay-Steps-'+lang+'.html');
        assert.equal(href.split(',',1)[0],'data:text/html;charset=utf-8;base64');
        assert.equal(Buffer.from(href.slice(href.indexOf(',')+1),'base64').toString('utf8'),
          fs.readFileSync(path.join(__dirname,'../docs/steps-'+lang+'.html'),'utf8').replace(/\r\n/g,'\n'));
      } else assert.equal(href,'steps-'+lang+'.html');
    }
    await at('#windows').screenshot({path:path.join(out,'tour-steps-zh.png')});
    for (const tab of ['steps','find','gif','play','mark','read']) {
      await click('tour-'+tab);
      assert(await at('#tour-image [data-panel="'+tab+'"] .zh-pic').isVisible());
      await click('tour-image');
      assert.equal(await at('#tour-zoom img').getAttribute('alt'),
        await at('#tour-image [data-panel="'+tab+'"] .zh-pic').getAttribute('alt'));
      await page.keyboard.press('Escape');
    }
    await click('tour-play');
    await page.keyboard.press('ArrowRight');
    assert.equal(await at('#tour-mark').getAttribute('aria-pressed'),'true');
    assert(await at('#tour-image [data-panel="mark"] .zh-pic').isVisible());
    await click('tour-image');
    assert(await at('#tour-zoom img').isVisible());
    await click('tour-next');
    assert.equal(await at('#tour-zoom img').getAttribute('alt'),await at('.zh-shot').getAttribute('alt'));
    await page.keyboard.press('ArrowLeft');
    assert.equal(await at('#tour-mark').getAttribute('aria-pressed'),'true');
    await click('tour-prev');
    assert.equal(await at('#tour-play').getAttribute('aria-pressed'),'true');
    await page.keyboard.press('Escape');
    await at('#tour-zoom').waitFor({state:'hidden'});
    await click('tour-read');
    assert(await at('#tour-image .zh-shot').isVisible());
    await click('language');
    assert(await at('#tour-image .en-shot').isVisible());
    await click('tour-image');
    assert.equal(await at('#tour-zoom img').getAttribute('alt'),await at('.en-shot').getAttribute('alt'));
    await click('tour-close');
    await click('tour-play');
    await click('language');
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
    await click('duoToggle');
    assert(await at('#duo').isVisible() && await at('#share').isHidden());
    assert.match(await at('#before').getAttribute('src'),/^data:image\/jpeg/);
    assert.match(await at('.badge.last').textContent(),/2\.52/);
    await click('blend');
    assert(!new URL(page.url()).searchParams.has('compare'));
    await click('duoToggle');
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
    await layout(1440,960);
    await page.goto(base+'?lang=zh&compare=AB&at=42&unused=private',{waitUntil:'load'});
    assert(await at('#duo').isVisible() && await at('#film').isHidden());
    assert.equal(await at('#divider').inputValue(),'42');
    assert.equal(await at('#fraction').innerText(),'A 42%');
    assert.equal(await page.evaluate(() => document.activeElement.id),'divider');
    await snap('split-zh');
    await page.keyboard.press('ArrowRight');
    assert.equal(await at('#divider').inputValue(),'43');
    await page.keyboard.press('Home');
    assert.equal(await at('#divider').inputValue(),'0');
    await page.keyboard.press('End');
    assert.equal(await at('#divider').inputValue(),'100');
    const slide = await at('#divider').boundingBox();
    await page.mouse.move(slide.x+slide.width/2,slide.y+slide.height/2);
    await page.mouse.down();
    await page.mouse.move(slide.x+slide.width*.3,slide.y+slide.height*.35,{steps:7});
    await page.mouse.up();
    assert(Math.abs(Number(await at('#divider').inputValue())-30)<=2,'mouse controls wipe');
    await at('#divider').dblclick();
    assert.equal(await at('#divider').inputValue(),'50');
    await at('[data-pair=BC]').click();
    await click('blend');
    assert(await at('#wipe').evaluate(e => e.classList.contains('blended')));
    assert.equal(await at('#before').evaluate(e => getComputedStyle(e).opacity),'0.5');
    assert.equal(await at('#before').getAttribute('src'),await at('.still img').nth(1).evaluate(e=>e.src));
    await at('#divider').press('ArrowLeft');
    await at('#line').fill('Private edited hint');
    await click('share');
    const link = await page.evaluate(()=>window.copied);
    assert.equal(link,'https://a842869143-source.github.io/cuereplay/?lang=zh&compare=BC&mode=blend&at=49');
    const exportView = async () => {
      const done = page.waitForEvent('download',{timeout:5000});
      await click('save');
      const file = await done;
      assert.equal(file.suggestedFilename(),'CueReplay-BC.png');
      const png = fs.readFileSync(await file.path());
      assert(png.readUInt32BE(16)===1488 && png.readUInt32BE(20)===954 && png.length>100000);
      return png;
    };
    const saved = await exportView();
    await at('#line').fill('Second hint');
    assert(saved.equals(await exportView()), 'edited answers do not change PNG pixels');
    await page.evaluate(()=>{window.noCopy=true;});
    await click('share');
    assert.equal(await at('#url').inputValue(), link);
    assert(await at('#url').isVisible());
    await click('language');
    assert(await at('#url').isHidden());
    assert.equal(await at('#line').inputValue(),'Second hint');
    if (!base.startsWith('file:')) {
      assert.equal(new URL(page.url()).searchParams.get('mode'),'blend');
      assert.equal(new URL(page.url()).searchParams.get('at'),'49');
    }
    await layout(390,844);
    await at('.deck').evaluate(e=>e.scrollIntoView({block:'start'}));
    await snap('blend-mobile-en');
    for (const locale of ['en','zh']) {
      if (locale === 'zh') await click('language');
      for (const width of widths) {
        await layout(width,844);
        assert(await page.evaluate(() => ['.cap','.compare-tools','#pairs','#effects','.share'].every(
          selector => {
            const node=document.querySelector(selector);
            const r=node.getBoundingClientRect();
            return node.scrollWidth<=node.clientWidth+1 && r.left>=0 && r.right<=innerWidth &&
              [...node.querySelectorAll('button')].every(b=>b.scrollWidth<=b.clientWidth+1);
          })), 'Comparison controls overflow at '+width+' in '+locale);
      }
    }
    await page.keyboard.press('Escape');
    assert(await at('#film').isVisible());
    assert.equal(await at('#line').inputValue(),'Second hint');
    await page.goto(base+'?lang=en&compare=AC&mode=blend&at=88',{waitUntil:'load'});
    assert.equal(await at('#pairs [aria-pressed=true]').getAttribute('data-pair'),'AC');
    assert.equal(await at('#blend').getAttribute('aria-pressed'),'true');
    assert.equal(await at('#divider').inputValue(),'88');
    await click('split');
    await click('question');
    assert(await at('#film').isVisible() && !await at('#duo').isVisible());
    await page.goto(base+'?lang=en&compare=AB&mode=surprise&at=-12',{waitUntil:'load'});
    assert.equal(await at('#split').getAttribute('aria-pressed'),'true');
    assert.equal(await at('#divider').inputValue(),'50');
    await page.goto(base+'?lang=en&compare=XX',{waitUntil:'load'});
    assert(await at('#film').isVisible() && !await at('#duo').isVisible());
    // A link names a sample pair and a sensitivity threshold, never an image path.
    await page.goto(base+'?lang=en&compare=AC&mode=diff&unused=private',{waitUntil:'load'});
    assert.equal(await at('#diff').getAttribute('aria-pressed'),'true');
    assert.equal(await at('#divider').inputValue(),'12');
    assert(await at('#threshold').isVisible());
    assert(await at('#difference').evaluate(c=>c.width===1440 && c.height===810));
    await at('#divider').press('ArrowLeft');
    await click('lensToggle');
    assert(await at('#probe').isVisible());
    assert.equal(await at('#colorA b').textContent(),'A');
    await page.waitForFunction(()=>document.querySelector('#colorB b').textContent==='C',null,{timeout:2500});
    await at('#probe').press('Shift+ArrowUp');
    await at('#scales [data-scale="8"]').click();
    await click('share');
    assert.equal(await page.evaluate(()=>window.copied),
      'https://a842869143-source.github.io/cuereplay/?lang=en&compare=AC&mode=diff&at=11');
    await page.keyboard.press('Escape');
    assert(await at('#lens').isHidden() && await at('#difference').isVisible());
    for (const locale of ['en','zh']) {
      if (locale === 'zh') await click('language');
      for (const width of widths) await toolbar(width,720,locale+' diff');
    }
    await toolbar(1280,720,'short screen');
    await at('.deck').evaluate(e=>e.scrollIntoView({block:'start'}));
    await snap('difference-zh');
    await click('split');
    assert.equal(await at('#divider').inputValue(),'50');
    await click('diff');
    assert.equal(await at('#divider').inputValue(),'11');
    await page.goto(base+'?lang=zh&compare=AB&mode=diff&at=98',{waitUntil:'load'});
    assert.equal(await at('#divider').inputValue(),'98');
    await at('#line').fill('private sample response');
    await click('localOpen');
    assert(await at('#localDesk').isVisible() && await at('#duo').isHidden());
    assert(await at('.reply').isHidden() && await at('#share').isHidden());
    await page.keyboard.press('Escape');
    assert(await at('#duo').isVisible() && await at('#threshold').isVisible());
    assert.equal(await at('#divider').inputValue(),'98');
    assert.equal(await at('#line').inputValue(),'private sample response');

    await page.goto(base+'?lang=en&local=1&play=1&compare=AB&unused=private',{waitUntil:'load'});
    assert(await at('#localDesk').isVisible());
    assert(await at('#field').isHidden() && await at('#film').isHidden());
    assert.equal(await page.evaluate(()=>document.activeElement.id),'slotA');
    if (!base.startsWith('file:')) assert.equal(new URL(page.url()).search,'?lang=en&local=1');
    await snap('local-open-en');
    // Generated images include two changes just below/above the default
    // threshold (30 vs 31 on a single channel), a neutral swatch and alpha.
    const makePng = async (variant,w=960,h=540) => Buffer.from(await page.evaluate(([variant,w,h])=>{
      const c = document.createElement('canvas');
      c.width=w; c.height=h;
      const p=c.getContext('2d');
      p.fillStyle='#000'; p.fillRect(0,0,w,h);
      if (variant===1) {
        p.fillStyle='rgb(30,0,0)'; p.fillRect(180,0,180,h);
        p.fillStyle='rgb(31,0,0)'; p.fillRect(360,0,180,h);
      }
      p.fillStyle='#808080'; p.fillRect(540,0,180,h);
      p.clearRect(720,0,180,h);
      if (variant===2) { p.fillStyle='#fff'; p.fillRect(0,0,w,h); }
      return c.toDataURL('image/png').split(',')[1];
    },[variant,w,h]),'base64');
    const file = (buffer,name='private-1.png') => ({name, mimeType:'image/png',buffer});
    const files = [file(await makePng(0)),file(await makePng(1),'private-2.png')];
    const pixel = (id,x,y) => at('#'+id).evaluate((c,[x,y])=>
      Array.from(c.getContext('2d').getImageData(x,y,1,1).data),[x,y]);
    const settled = () => page.waitForFunction(()=>{
      const hint = document.querySelector('#importStatus');
      return hint.hidden || hint.classList.contains('error') || /other image|再选一张/.test(hint.textContent);
    },null,{timeout:4500});
    const select = async (id,values) => {
      await at('#file'+id).setInputFiles(values);
      await settled();
    };
    const drop = async (id,kind) => {
      await at('#slot'+id).evaluate((slot,kind)=>{
        const transfer = new DataTransfer();
        const file = new File([new Uint8Array(kind==='huge' ? 20*1024*1024+1 : 12)],'drop.png',{type:'image/png'});
        for(let i=0;i<(kind==='many' ? 3 : 1);i++) transfer.items.add(file);
        for(const type of ['dragover','drop']) {
          const e=new DragEvent(type,{dataTransfer:transfer,bubbles:true,cancelable:true});
          slot.dispatchEvent(e);
          if(!e.defaultPrevented) throw Error('File would navigate the page');
        }
      },kind);
      await settled();
    };
    const rejects = async (pattern) => {
      assert.match(await at('#importStatus').textContent(),pattern);
      assert(await at('#importStatus.error').isVisible());
    };
    await drop('A','many'); await rejects(/one or two/);
    await drop('B','huge'); await rejects(/8192/);
    const fake=Buffer.from('<svg xmlns="http://www.w3.org/2000/svg"><text>Not a bitmap</text></svg>');
    await select('A',file(fake)); await rejects(/still PNG/);
    const enormous=Buffer.from(files[0].buffer);
    enormous.writeUInt32BE(8193,16);
    await select('A',file(enormous)); await rejects(/8192/);
    enormous.writeUInt32BE(6000,16); enormous.writeUInt32BE(4001,20);
    await select('A',file(enormous)); await rejects(/8192/);
    const animated=Buffer.from(files[0].buffer);
    animated.write('acTL',37);
    await select('A',file(animated)); await rejects(/still PNG/);
    assert(await at('#duo').isHidden());
    await select('A',files[0]);
    assert(await at('#duo').isHidden() && await at('#swap').isDisabled());
    await select('B',files[1]);
    assert(await at('#duo').isVisible() && await at('#swap').isEnabled());
    assert(await at('#pairs').isHidden() && await at('#share').isHidden());
    assert.equal(await at('#fileA').inputValue(),'');
    assert.equal(await at('#fileB').inputValue(),'');
    assert(!(await page.content()).includes('private-1.png'));
    assert.deepEqual(await pixel('photoA',800,20),[10,13,17,255]);
    await at('#divider').press('ArrowLeft');
    assert.equal(await at('#divider').inputValue(),'49');
    await click('blend'); await click('diff');
    assert.equal(await at('#divider').inputValue(),'12');
    assert.equal(await at('#changed').textContent(),'18.75%');
    assert.equal(await at('#pixelCount').textContent(),'97,200 / 518,400 px');
    assert.deepEqual(await pixel('difference',10,10),[0,0,0,255]);
    assert.deepEqual(await pixel('difference',200,10),[0,0,0,255]);
    assert.deepEqual(await pixel('difference',400,10),[255,162,48,255]);
    assert.deepEqual(await pixel('difference',600,10),[24,32,41,255]);
    await at('#divider').press('Home');
    assert.deepEqual(await pixel('difference',200,10),[255,162,47,255]);
    assert.equal(await at('#changed').textContent(),'37.5%');
    await at('#divider').press('End');
    assert.deepEqual(await pixel('difference',400,10),[0,0,0,255]);
    assert.equal(await at('#changed').textContent(),'0%');
    await at('#divider').dblclick();
    assert.equal(await at('#divider').inputValue(),'12');
    await click('split');
    assert.equal(await at('#divider').inputValue(),'49');
    await click('swap');
    assert.deepEqual(await pixel('photoA',400,10),[31,0,0,255]);
    await click('swap'); await click('diff');
    const capture = page.waitForEvent('download',{timeout:5000});
    await click('save');
    const exportFile = await capture;
    assert.equal(exportFile.suggestedFilename(),'CueReplay-AB.png');
    const output = fs.readFileSync(await exportFile.path());
    assert.equal(output.readUInt32BE(16),1008);
    assert.equal(output.readUInt32BE(20),684);
    assert(!output.includes('private-1.png'));
    const savedPixel = await page.evaluate(async data=>{
      const im = new Image();
      im.src='data:image/png;base64,'+data;
      await im.decode();
      const c=document.createElement('canvas');
      c.width=c.height=1;
      const p=c.getContext('2d');
      p.drawImage(im,-424,-82);
      return Array.from(p.getImageData(0,0,1,1).data);
    },output.toString('base64'));
    assert.deepEqual(savedPixel,[255,162,48,255]);
    const point = (x,y) => page.waitForFunction(([x,y])=>{
      const here=document.querySelector('#point').textContent.replace(/\s+/g,' ');
      return here==='x '+x+' y '+y;
    },[x,y],{timeout:3000});
    const color = id => at('#color'+id+' span').textContent();
    const aim = async (x,y) => {
      const box=await at('#probe').boundingBox();
      await page.mouse.click(box.x+x*box.width, box.y+y*box.height);
    };
    await click('lensToggle');
    await point(480,270);
    assert.equal(await color('A'),'#000000');
    assert.equal(await color('B'),'#1F0000');
    await at('#probe').press('ArrowRight');
    await at('#probe').press('Shift+ArrowUp');
    await point(481,260);
    await at('#scales [data-scale="8"]').click();
    assert.equal(await at('#scales [aria-pressed=true]').textContent(),'8×');
    await click('blend');
    await point(481,260);
    assert.equal(await at('#divider').inputValue(),'49');
    assert(await at('#threshold').isVisible() && await at('#measure').isHidden());
    await aim(.865,.5);
    await page.waitForFunction(()=>document.querySelector('#colorA span').textContent==='#0A0D11',null,{timeout:2500});
    await at('#probe').press('Enter');
    await point(480,270);
    await click('diff');
    // Moving the inspection point never adds a cursor, loupe or HEX string to the export.
    const inspectDownload = page.waitForEvent('download',{timeout:5000});
    await click('save');
    assert(fs.readFileSync(await (await inspectDownload).path()).equals(output));
    await page.keyboard.press('Escape');
    assert(await at('#lens').isHidden() && await at('#localDesk').isVisible());
    assert.equal(await color('B'),'');
    assert(await at('#detailB').evaluate(c=>!c.width && !c.height));
    // An invalid pair replacement must not replace even the first slot.
    await select('A',[files[1],file(fake)]);
    await rejects(/still PNG/);
    assert.deepEqual(await pixel('photoA',400,10),[0,0,0,255]);
    assert.deepEqual(await pixel('difference',400,10),[255,162,48,255]);
    for (const locale of ['en','zh']) {
      if (locale==='zh') await click('language');
      for (const width of widths) await toolbar(width,844,locale+' local diff');
    }
    await select('B',[file(await makePng(2,540,960)),files[0]]);
    assert.equal(await at('#diff').getAttribute('aria-pressed'),'true');
    assert.match(await at('#adjust').textContent(),/居中/);
    assert.deepEqual(await pixel('difference',0,0),[10,13,17,255]);
    assert.deepEqual(await pixel('difference',480,480),[255,224,135,255]);
    assert.equal(await at('#changed').textContent(),'100%');
    assert.equal(await at('#pixelCount').textContent(),'291,600 / 291,600 px');
    await page.keyboard.press('m');
    await point(480,480);
    await aim(.01,.01);
    await point(210,210);
    await at('#probe').press('ArrowUp');
    await point(210,210);
    await aim(.99,.99);
    await point(749,749);
    await page.keyboard.press('Escape');
    await at('#share').evaluate(button=>button.click());
    assert.equal(await page.evaluate(()=>window.copied),undefined);
    if (!base.startsWith('file:')) assert.equal(new URL(page.url()).search,'?lang=zh&local=1');
    // Real JPEG and WebP files from the repository, delivered via picker and drop.
    const art = name=>path.resolve(__dirname,'../docs/art',name);
    await select('A',[art('f0.jpg'),art('f7.jpg')]);
    await toolbar(390,844,'Chinese comparison');
    await snap('local-diff-mobile-zh');
    await click('tour-image');
    await page.keyboard.press('Escape');
    assert(await at('#tour-zoom').isHidden() && await at('#localDesk').isVisible(),'Escape closes screenshot without discarding local images');
    await page.evaluate(data=>{
      const transfer = new DataTransfer();
      transfer.items.add(new File([Uint8Array.from(atob(data),x=>x.charCodeAt(0))],'private.webp',{type:'image/webp'}));
      document.querySelector('#slotB').dispatchEvent(new DragEvent('drop',{dataTransfer:transfer,bubbles:true,cancelable:true}));
    },fs.readFileSync(art('read-en.webp')).toString('base64'));
    await settled();
    assert(await at('#importStatus').isHidden());
    const sourceSize = await at('.en-shot').evaluate(im=>im.naturalWidth+' × '+im.naturalHeight);
    assert((await at('#slotB').getAttribute('aria-label')).includes(sourceSize));
    await click('leaveLocal');
    assert(await at('#film').isVisible() && await at('#localDesk').isHidden());
    assert(await page.evaluate(()=>['#photoA','#photoB','#difference','.slot canvas'].every(
      sel=>[...document.querySelectorAll(sel)].every(canvas=>!canvas.width&&!canvas.height))));
    // Simulate Clear while decode is outstanding, then start a fresh session.
    await click('localOpen');
    const delayDecode = () => page.evaluate(()=>{
      window.finishRead=window.lateBitmap=null;
      const original=window.createImageBitmap;
      window.createImageBitmap = async blob => {
        const bitmap = await original(blob);
        await new Promise(resolve=>{window.finishRead=resolve;});
        window.createImageBitmap=original;
        window.lateBitmap=bitmap;
        return bitmap;
      };
    });
    await delayDecode();
    await at('#fileA').setInputFiles(files);
    await page.waitForFunction(()=>window.finishRead);
    await page.keyboard.press('Escape');
    await click('localOpen');
    await page.evaluate(()=>window.finishRead());
    await page.waitForFunction(()=>window.lateBitmap && !window.lateBitmap.width);
    assert(await at('#duo').isHidden() && !await at('.slot.loaded').count());
    await select('B',files);
    assert(await at('#duo').isVisible());
    await page.evaluate(()=>window.dispatchEvent(new PageTransitionEvent('pagehide',{persisted:true})));
    assert(await at('#duo').isHidden() && !await at('.slot.loaded').count());
    assert.equal(await page.evaluate(()=>window.spoken),undefined);
    await click('leaveLocal');
    const dropImages = (id,items) => at('#'+id).evaluate((button,data)=>{
      const transfer=new DataTransfer();
      for(const encoded of data) {
        transfer.items.add(new File([Uint8Array.from(atob(encoded),x=>x.charCodeAt(0))],'private.png',{type:'image/png'}));
      }
      for(const type of ['dragover','drop']) {
        button.dispatchEvent(new DragEvent(type,{dataTransfer:transfer,bubbles:true,cancelable:true}));
      }
    },items.map(f=>f.buffer.toString('base64')));
    await dropImages('localOpen',files);
    await settled();
    assert(await at('#localDesk').isVisible() && await at('#duo').isVisible());
    assert.equal(await at('#split').getAttribute('aria-pressed'),'true');
    assert.deepEqual(await pixel('photoB',400,10),[31,0,0,255]);
    await click('leaveLocal');
    // Automatic placement waits for prior decodes. An older read may finish
    // after an invalid drop, but must not overwrite that more recent message.
    await delayDecode();
    await dropImages('localOpen',[files[0]]);
    await page.waitForFunction(()=>window.finishRead);
    await dropImages('localDesk',[files[1]]);
    await dropImages('localDesk',[...files,files[1]]);
    await page.evaluate(()=>window.finishRead());
    await page.waitForFunction(()=>!document.querySelector('#swap').disabled,null,{timeout:4500});
    assert(await at('#duo').isVisible());
    await rejects(/一次请选择/);
    assert.deepEqual(await pixel('photoA',400,10),[0,0,0,255]);
    assert.deepEqual(await pixel('photoB',400,10),[31,0,0,255]);
    await click('leaveLocal');
    await delayDecode();
    await dropImages('localOpen',[files[0]]);
    await page.waitForFunction(()=>window.finishRead);
    await dropImages('slotA',[files[1]]);
    await page.evaluate(()=>window.finishRead());
    await settled();
    assert(await at('#duo').isHidden() && await at('#slotA.loaded').isVisible());
    await select('B',files[0]);
    assert.deepEqual(await pixel('photoA',400,10),[31,0,0,255]);
    await click('leaveLocal');
    await click('duoToggle');
    assert(await at('#share').isVisible());

    // Synthetic paste events cover image files only. Never access the system clipboard.
    await page.goto(base+'?lang=en',{waitUntil:'load'});
    const paste = (items,selector) => page.evaluate(([files,selector])=>{
      const transfer=new DataTransfer();
      transfer.setData('text/plain','private clipboard text');
      transfer.setData('text/html','<img src="https://example.invalid/hidden.png">');
      for (const body of files) transfer.items.add(new File(
        [Uint8Array.from(atob(body),c=>c.charCodeAt(0))],'clipboard-secret.png',{type:'image/png'}));
      const event=new ClipboardEvent('paste',{clipboardData:transfer,bubbles:true,cancelable:true});
      (selector?document.querySelector(selector):document.activeElement).dispatchEvent(event);
      return event.defaultPrevented;
    },[items.map(f=>f.buffer.toString('base64')),selector]);
    assert.equal(await paste([],'body'),false);
    assert.equal(await paste(files,'#line'),false);
    assert(await at('#localDesk').isHidden());
    await delayDecode();
    assert(await paste([files[0]],'body'));
    await page.waitForFunction(()=>!!window.finishRead);
    assert(await paste([files[1]]));
    await page.evaluate(()=>window.finishRead());
    await settled();
    assert(await at('#duo').isVisible());
    assert.deepEqual(await pixel('photoA',400,10),[0,0,0,255]);
    assert.deepEqual(await pixel('photoB',400,10),[31,0,0,255]);
    assert(await paste([files[0]]));
    await settled();
    await rejects(/Press A or B/);
    assert.deepEqual(await pixel('photoB',400,10),[31,0,0,255]);
    await page.keyboard.press('a');
    assert.match(await at('#importStatus').textContent(),/replace image A/);
    await at('#divider').focus();
    assert(await at('#importStatus').isHidden());
    await page.keyboard.press('b');
    assert.equal(await page.evaluate(()=>document.activeElement.id),'slotB');
    assert(await paste([files[0]]));
    await settled();
    assert.deepEqual(await pixel('photoB',400,10),[0,0,0,255]);
    assert(await paste(files));
    await settled();
    await click('diff');
    await page.keyboard.press('m');
    await point(480,270);
    assert.equal(await page.evaluate(()=>window.copied),undefined);
    await click('colorB');
    assert.equal(await page.evaluate(()=>window.copied),'#1F0000');
    await page.evaluate(()=>window.noCopy=true);
    await click('colorA');
    assert.equal(await page.evaluate(()=>window.getSelection().toString()),'#000000');
    await click('swap');
    await page.waitForFunction(()=>document.querySelector('#colorA span').textContent==='#1F0000',null,{timeout:2500});
    await click('swap');
    for (const locale of ['en','zh']) {
      if (locale==='zh') await click('language');
      for (const width of [...widths,1040,1039]) await toolbar(width,760,locale+' inspector');
      await toolbar(390,844,'phone inspector');
      await page.evaluate(()=>window.scrollTo(0,0));
      await snap('inspect-mobile-'+locale);
    }
    assert(!/clipboard-secret|private clipboard text/.test(await page.content()));
    assert(!/clipboard-secret|FFCC76|1F0000/.test(page.url()));
    // Tiny pictures must keep their native grid. A single-pixel change must
    // not be rounded to 0%, even on a much larger comparison surface.
    const twoTone=async(w,h,fill,pixel)=>file(Buffer.from(await page.evaluate(([w,h,fill,pixel])=>{
      const c=document.createElement('canvas');
      c.width=w; c.height=h;
      const ctx=c.getContext('2d');
      ctx.fillStyle=fill; ctx.fillRect(0,0,w,h);
      ctx.fillStyle=pixel; ctx.fillRect(w>>1,h>>1,1,1);
      return c.toDataURL().split(',')[1];
    },[w,h,fill,pixel]),'base64'));
    const big=await twoTone(1200,1200,'#000','#fff');
    await select('A',[big,big]);
    assert.equal(await at('#changed').textContent(),'0%');
    await at('#probe').scrollIntoViewIfNeeded();
    await aim(.95,.95);
    await page.waitForFunction(()=>/x 1\d{3}\s+y 1\d{3}/.test(document.querySelector('#point').textContent),null,{timeout:2500});
    for (const width of [901,320]) await toolbar(width,844,'four-digit coordinates');
    const tiny=[await twoTone(9,9,'#000','#000'),await twoTone(9,9,'#000','#fff')];
    await select('A',tiny);
    await at('#probe').press('Enter');
    await point(4,4);
    assert.equal(await color('B'),'#FFFFFF');
    assert.equal(await at('#changed').textContent(),'1.23%');
    assert.equal(await at('#pixelCount').textContent(),'1 / 81 px');
    await at('#probe').press('ArrowRight');
    await point(5,4);
    assert.equal(await color('B'),'#000000');
    const solid=await twoTone(256,128,'#000','#000');
    await select('A',[solid,await twoTone(256,128,'#000','#fff')]);
    assert.equal(await at('#changed').textContent(),'<0.01%');
    await select('B',await twoTone(256,128,'#fff','#000'));
    assert.equal(await at('#changed').textContent(),'>99.99%');
    await page.evaluate(()=>window.dispatchEvent(new PageTransitionEvent('pagehide',{persisted:true})));
    assert(await page.evaluate(()=>[...document.querySelectorAll('#duo canvas,.slot canvas')]
      .every(c=>c.width===0 && c.height===0)));
    assert.equal(await at('#point').textContent(),'');
    assert.equal(await at('#changed').textContent(),'');
    assert.equal(await color('B'),'');
    assert.deepEqual(problems,[]);
    console.log('PASS synchronized loupe, keyboard, pointer, clipboard events, color copy/fallback, overlap statistics, tiny images and private export');
    console.log('PASS diff thresholds, pixel colors, letterboxing, local selection, file limits, swap, failed replacement, stale decode, private URLs and exported PNG pixels');
    console.log('PASS practice page, offline policy, locales, day/dusk themes, responsive actions, local-only speech selection, copy fallback, keyboard, pointer, miss, clear, retry, cancel, linked frames, flight entry, split, blend, private PNG and comparison links');
  } finally { await browser.close(); }
}
function siteAsset(url) {
  const file = new URL(url,'http://localhost').pathname.slice(1) || 'index.html';
  const mime = {html:'text/html',css:'text/css',js:'text/javascript',jpg:'image/jpeg',png:'image/png',webp:'image/webp',woff2:'font/woff2'};
  if (!/^(index\.html|steps-(zh|en)\.html|play\.(js|css)|type\/outfit-latin\.woff2|art\/(Logo\.png|canyon\.jpg|f(0|7|12)\.jpg|(read|playback|export|steps|words|gif)-(en|zh)\.webp|horizon-(day|dusk)\.webp))$/.test(file)) {
    return {status:404,body:''};
  }
  return {status:200,contentType:mime[file.split('.').pop()],body:fs.readFileSync(path.resolve(__dirname,'../docs',file))};
}
async function main() {
  if (base !== '--site') return check();
  const server = require('node:http').createServer((req,res) => {
    const asset = siteAsset(req.url);
    if (asset.contentType) res.setHeader('Content-Type',asset.contentType);
    res.writeHead(asset.status);
    res.end(asset.body);
  });
  await new Promise(resolve => server.listen(0,'127.0.0.1',resolve));
  base = 'http://127.0.0.1:' + server.address().port + '/';
  try { await check(); } finally { server.close(); }
}
main().catch(e => {console.error(e.stack, problems); process.exitCode = 1; });
