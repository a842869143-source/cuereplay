'use strict';

// Optional maintainer script. Run from the repository root with Playwright,
// Chrome and FFmpeg available. All artwork and screenshots are local.
const fs = require('node:fs');
const path = require('node:path');
const {execFileSync} = require('node:child_process');
const {pathToFileURL} = require('node:url');
const {chromium} = require('playwright');

const out = 'docs/brand';
const assets = pathToFileURL(path.resolve('docs') + path.sep).href;
const pageFor = (css, content) => `<!doctype html><meta charset="utf-8"><base href="${assets}">
  <style>
    @font-face{font-family:Outfit;src:url("type/outfit-latin.woff2");font-weight:400 900}
    *{box-sizing:border-box}
    body{margin:0;font-family:Outfit,"Noto Sans SC","Microsoft YaHei UI",sans-serif}
    article{position:relative;isolation:isolate;overflow:hidden}
    img,svg{display:block}
    ${css}
  </style><article>${content}</article>`;

const glyphs = {
  win:'<path fill="currentColor" d="M2 2h9v9H2zm11 0h9v9h-9zM2 13h9v9H2zm11 0h9v9h-9z"/>',
  play:'<path fill="currentColor" d="M5 3q0-1.4 1.5-.6l15 8.7q1.3.9 0 1.8l-15 8.7Q5 22.4 5 21Z"/>',
  down:'<path d="M12 3v13m-6-6 6 6 6-6M4 17v4h16v-4" stroke="currentColor" fill="none" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round"/>',
  expand:'<path d="M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6" stroke="currentColor" fill="none" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>'
};
const glyph = id => `<svg viewBox="0 0 24 24">${glyphs[id]}</svg>`;

function cover(kind, dark, zh, compact=false) {
  const release = kind==='release', social = kind==='social';
  const theme = dark ? 'dusk' : 'day', lang = zh ? 'zh' : 'en';
  const text = zh ? '回看 12 秒，找出变化。<br>圈住一行字，听它读出来。'
    : 'Slide between frames.<br>Hear the words you missed.';
  const sub = release ? `<div class="version">${glyph('win')} Windows x64 <b></b> v0.3.0</div>`
    : `<div class="lead">${text}</div>`;
  return pageFor(`
    article{width:1120px;height:460px;border-radius:18px;color:${dark?'#fff':'#0c213a'};
      background:url("art/horizon-${theme}.webp") center / cover}
    article::before{content:"";position:absolute;inset:0;z-index:-1;
      background:linear-gradient(110deg,${dark?'#00112610 15%,#01152e47 34%':'#f4f9ff38 15%,#f7fbff28 34%'},transparent 53%)}
    .copy{position:absolute;left:54px;top:120px}
    .mark{display:flex;align-items:center;gap:16px;font-size:75px;font-weight:735;letter-spacing:-2.25px;line-height:1}
    .mark img{width:75px;filter:drop-shadow(0 4px 8px #07192b1c)}
    .lead{font-weight:${zh?530:490};font-size:34px;line-height:${zh?1.3:1.23};letter-spacing:-.6px;margin:24px 0 0 2px}
    .version{display:flex;align-items:center;gap:14px;font-size:34px;font-weight:550;margin:22px 0 0 3px}
    .version svg{width:33px}
    .version b{width:6px;height:6px;border-radius:50%;background:currentColor}
    .app{width:533px;right:36px;top:39px;position:absolute;border-radius:10px;
      box-shadow:0 23px 55px -12px #020d20a8,0 0 0 1px #fff4}
    .voice{width:321px;position:absolute;top:324px;right:292px;filter:drop-shadow(0 11px 21px #020a18a6)}
    ${compact ? `
    article{width:640px;height:664px;border-radius:0;background-position:49% center}
    article::before{background:linear-gradient(${dark?'#041834bc 12%,#0719308a 26%':'#f7fbffd9 12%,#f7fbff91 26%'},transparent 54%)}
    .copy{top:38px;left:0;width:100%;text-align:center}
    .mark{justify-content:center;font-size:70px;letter-spacing:-2.1px;gap:15px}
    .mark img{width:69px}
    .lead{font-size:31px;line-height:1.22;letter-spacing:-.4px;margin:16px 0 0}
    .version{justify-content:center}
    .app{top:218px;right:46px;width:548px}
    .voice{top:529px;right:127px;width:386px}
    ` : ''}
    ${social ? `
    article{width:640px;height:320px;border-radius:0}
    .mark{font-size:43px;letter-spacing:-1.3px;gap:10px}
    .mark img{width:43px}
    .copy{top:96px;left:28px}
    .lead{font-size:19px;margin-top:13px;letter-spacing:-.3px}
    .app{top:43px;right:20px;width:304px;border-radius:6px}
    .voice{top:218px;right:131px;width:210px}
    ` : ''}`,
    `<div class="copy"><div class="mark"><img src="art/Logo.png">CueReplay</div>${sub}</div>
     <img class="app" src="images/compare-${lang}.png">
     <img class="voice" src="images/bar-${lang}.png">`);
}

function button(play, zh) {
  const label = play ? (zh?'在线试玩':'Play demo') : (zh?'下载 Windows 版':'Windows ZIP');
  return pageFor(`
    article{display:flex;align-items:center;justify-content:center;gap:9px;
      font-size:${zh?16:18}px;letter-spacing:-.2px;font-weight:620;
      width:${play?132:202}px;height:52px;border-radius:10px;
      background:${play?'#192736':'#ffca76'};color:${play?'#fff':'#17212a'};
      border:1px solid ${play?'#8193a866':'#d7a25966'}}
    svg{width:19px;height:19px}svg:last-child{width:18px;height:18px;margin-left:2px}`,
    glyph(play?'play':'win')+label+(play?'':glyph('down')));
}

function frame(letter, source, time) {
  return pageFor(`
    article{width:360px;height:260px;border-radius:14px;background:#171e26;color:#fff}
    img{width:100%;height:auto}
    div{position:absolute;inset:auto 17px 11px 14px;display:flex;gap:12px;align-items:center;
      font-size:25px;font-weight:510;line-height:1;font-variant-numeric:tabular-nums}
    b{display:grid;place-items:center;border-radius:7px;background:${letter==='B'?'#ffca76':'#f3f7fd'};
      color:#122033;width:35px;height:35px;font-size:24px;font-weight:720}
    svg{width:23px;height:23px;margin-left:auto}`,
    `<img src="art/f${source}.jpg"><div><b>${letter}</b>${time} s${glyph('expand')}</div>`);
}

async function main() {
  fs.mkdirSync(out,{recursive:true});
  fs.mkdirSync('build/brand',{recursive:true});
  const browser=await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome',headless:true});
  try {
    const page=await browser.newPage({viewport:{width:1200,height:730},deviceScaleFactor:2});
    const render=async (name,html) => {
      const file = path.resolve('build/brand/'+name+'.html');
      fs.writeFileSync(file,html);
      await page.goto(pathToFileURL(file).href);
      await page.evaluate(async()=>{
        await document.fonts.ready;
        if (!document.fonts.check('780 75px Outfit')) throw Error('Missing display face');
        await Promise.all(Array.from(document.images,img=>img.decode()));
        const bg = getComputedStyle(document.querySelector('article')).backgroundImage;
        if(bg.startsWith('url("')) {
          const img=new Image();
          img.src=bg.slice(5,-2);
          await img.decode();
        }
      });
      const art=page.locator('article');
      if(name.startsWith('cta-')) return art.screenshot({path:out+'/'+name+'.png',omitBackground:true});
      await art.screenshot({path:'build/brand/'+name+'.png',scale:'css',omitBackground:true});
      if(name.startsWith('compact-') || name==='social')
        return art.screenshot({path:out+'/'+name+'.jpg',quality:92});
      const bitmap = 'build/brand/'+name+'@2x.png';
      await art.screenshot({path:bitmap,omitBackground:true});
      execFileSync('ffmpeg',['-v','error','-nostdin','-y','-i',bitmap,'-c:v','libwebp','-quality','93',
        '-compression_level','6','-frames:v','1',out+'/'+name+'.webp']);
    };
    // Encode the unchanged Windows OCR captures for Pages and the offline bundle.
    for (const lang of ['en','zh']) {
      if (!fs.existsSync('build/screens/read-'+lang+'.png')) continue;
      execFileSync('ffmpeg',['-v','error','-nostdin','-y','-i','build/screens/read-'+lang+'.png',
        '-c:v','libwebp','-quality','94','-compression_level','6','-frames:v','1','docs/art/read-'+lang+'.webp']);
    }
    const releaseOnly = process.argv.includes('--release-only');
    const compact = process.argv.includes('--compact');
    for(const dark of [true,false]) {
      const scheme=dark?'dusk':'day';
      await render('compact-release-'+scheme,cover('release',dark,false,true));
      if(!compact) await render('release-'+scheme,cover('release',dark,false));
      if(releaseOnly) continue;
      for(const zh of [true,false]) {
        const suffix=scheme+(zh?'-zh':'');
        await render('compact-'+suffix,cover('readme',dark,zh,true));
        if(!compact) await render('cover-'+suffix,cover('readme',dark,zh));
      }
    }
    if(!releaseOnly) {
      for(const zh of [true,false]) for(const play of [false,true])
        await render('cta-'+(play?'flight':'windows')+(zh?'-zh':''),button(play,zh));
      await render('social',cover('social',true,false));
      await render('frame-a',frame('A',0,'−4.80'));
      await render('frame-b',frame('B',7,'−2.00'));
      await render('frame-c',frame('C',12,'0.00'));
    }
    console.log('Rendered CueReplay graphics in docs/brand.');
  } finally { await browser.close(); }
}
main().catch(e=>{console.error(e.message); process.exitCode=1;});
