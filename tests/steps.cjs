'use strict';

// Exercise files produced by the C# exporter, opening them as real file: pages.
// --examples checks the two published samples on machines without a WPF build.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {pathToFileURL} = require('node:url');
const {chromium} = require('playwright');
const root = path.resolve(__dirname, '..');
const out = path.join(root, 'build', 'web');
const examples = process.argv.includes('--examples');
fs.mkdirSync(out, {recursive:true});

async function test() {
  const browser = await chromium.launch({channel:process.env.BROWSER_CHANNEL || 'chrome', headless:true});
  const issues = [];
  let views = 0;
  try {
    for (const lang of ['zh','en']) {
      const sample = examples ? 'docs/steps-'+lang+'.html' : 'build/screens/guide-'+lang+'.html';
      for (const [name,count] of [[sample,3],...(examples ? [] : [['build/fixtures/steps-long-'+lang+'.html',12],['build/fixtures/step-one-'+lang+'.html',1]])]) {
        const url = pathToFileURL(path.join(root,name)).href;
        const page = await browser.newPage({reducedMotion:'reduce'});
        page.setDefaultTimeout(4000);
        page.on('pageerror', e=>issues.push(e.message));
        page.on('console', m=>{if (m.type()==='error') issues.push(m.text().slice(0,160));});
        page.on('request',r=>{
          if (r.url().startsWith('data:')) return;
          if (r.url()!==url || r.method()!=='GET' || r.resourceType()!=='document') issues.push('Unexpected resource '+r.resourceType());
        });
        await page.goto(url);
        await page.waitForSelector('body.ready');
        assert.equal(await page.locator('article').count(),count);
        assert.equal(await page.locator('nav a').count(),count);
        assert.equal(await page.locator('.tools').isVisible(),count>1);
        assert.equal(await page.locator('nav').isVisible(),count>1);
        assert.equal(await page.locator('html').getAttribute('lang'),lang==='en'?'en':'zh-CN');
        assert.equal(await page.locator('h1').textContent(),await page.title());
        assert(await page.evaluate(async count=>{
          for(const img of document.querySelectorAll('article img')){
            if(!img.src.startsWith('data:image/'+(count===3?'jpeg':'png')+';base64,')) return false;
            await img.decode();
            if(!img.naturalWidth || !img.naturalHeight) return false;
          }
          return true;
        },count));
        if (count===12) {
          assert((await page.locator('#s1 p').textContent()).includes('<em>&%LANG%'));
          assert.equal(await page.locator('article em').count(),0);
          assert(await page.evaluate(()=>{
            const ctx=document.createElement('canvas').getContext('2d');
            for (const img of document.querySelectorAll('article img')) {
              ctx.drawImage(img,0,0,256,144);
              if(Math.max(...ctx.getImageData(20,16,1,1).data.slice(0,3))>10) return false;
            }
            return true;
          }),'Masked pixels must be black after decoding embedded JPEGs');
        }
        async function at(n){
          assert.equal(await page.locator('article:visible').count(),1);
          assert.equal(await page.locator('article:visible').getAttribute('id'),'s'+n);
          assert.equal(await page.locator('nav a[aria-current=step]').getAttribute('href'),'#s'+n);
        }
        for (const [width,height,colorScheme] of [[1280,800,'dark'],[980,600,'light'],[768,1024,'dark'],[390,844,'light'],[320,568,'dark']]) {
          await page.setViewportSize({width,height});
          await page.emulateMedia({colorScheme,media:'screen'});
          const contrast=await page.locator('.top').evaluate(el=>{
            const luminance=value=>value.match(/\d+/g).slice(0,3)
              .map(byte=>Number(byte)/255)
              .map(v=>v<=.04045?v/12.92:((v+.055)/1.055)**2.4)
              .reduce((sum,v,i)=>sum+v*[.2126,.7152,.0722][i],0);
            const style=getComputedStyle(el);
            const text=luminance(style.color),surface=luminance(style.backgroundColor);
            return (Math.max(text,surface)+.05)/(Math.min(text,surface)+.05);
          });
          assert(contrast>=4.5,'Guide header contrast '+contrast+' in '+colorScheme);
          await page.keyboard.press('Home');
          await at(1);
          if (count>1) {
            assert(await page.isDisabled('#compare'));
            await page.locator('#next').click();
            await at(2);
            await page.locator('#compare').click();
            await at(1);
            assert.equal(await page.locator('#compare').getAttribute('aria-pressed'),'true');
            await page.keyboard.press('Escape');
            await at(2);
            await page.locator('article:visible .view').click();
            assert(await page.isVisible('dialog'));
            await page.keyboard.press('Escape');
            assert(!await page.isVisible('dialog'));
            await at(2);
            await page.keyboard.press('End');
            await at(count);
            assert(await page.isDisabled('#next'));
            assert(await page.evaluate(()=>{
              const r=document.querySelector('nav').getBoundingClientRect();
              const a=document.querySelector('[aria-current=step]').getBoundingClientRect();
              return a.left>=r.left-1 && a.right<=r.right+1 && a.top>=r.top-1 && a.bottom<=r.bottom+1;
            }),'Thumbnail rail did not follow at '+width+'px');
            await page.keyboard.press('ArrowLeft');
            await at(count-1);
            await page.keyboard.press('ArrowRight');
            await at(count);
            await page.locator('nav a').nth(1).click();
            await at(2);
          }
          const overflow=await page.evaluate(()=>{
            const w=document.documentElement.clientWidth;
            if(document.documentElement.scrollWidth>w+1) return 'body';
            for (const el of document.querySelectorAll('h1,.top,.tools button,article:not([hidden]) *')) {
              const r=el.getBoundingClientRect();
              if(r.x<-1 || r.right>w+1) return el.outerHTML.slice(0,40);
            }
            return null;
          });
          assert.equal(overflow,null,name+' overflow at '+width+' '+overflow);
          if (count===3 && [1280,390,320].includes(width)) {
            await page.evaluate(()=>window.scrollTo(0,0));
            await page.screenshot({path:path.join(out,'steps-'+lang+'-'+width+'.png'),fullPage:true});
          }
          views++;
        }
        await page.emulateMedia({media:'print'});
        assert.equal(await page.locator('article:visible').count(),count,'All steps print');
        assert.equal(await page.locator('nav:visible,.tools:visible').count(),0);
        if(count>1){
          await page.emulateMedia({media:'screen'});
          await page.goto(url+'#s3');
          await at(3);
        }
        await page.close();
      }
      const plain=await browser.newPage({javaScriptEnabled:false});
      await plain.goto(pathToFileURL(path.join(root,sample)).href);
      assert.equal(await plain.locator('article:visible').count(),3,'All frames readable without JavaScript');
      await plain.close();
    }
    assert.deepEqual(issues,[]);
    console.log('PASS '+views+' local guide layouts, both languages, keyboard, comparison, zoom, print, no-script and no external requests');
  } finally { await browser.close(); }
}
test().catch(e=>{console.error(e); process.exitCode=1;});
