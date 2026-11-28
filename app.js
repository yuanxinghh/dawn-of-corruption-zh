import{validateAge}from'./age.mjs';
const gate=document.querySelector('#age-gate');const form=document.querySelector('#age-form');let page=null;
form.addEventListener('submit',event=>{event.preventDefault();const input=document.querySelector('#age');const verdict=validateAge(input.value);document.querySelector('#age-error').textContent=verdict.message||'';input.setAttribute('aria-invalid',String(!verdict.ok));if(!verdict.ok){input.focus();return;}page=document.createElement('div');page.id='page';page.append(document.querySelector('#site-content').content.cloneNode(true));document.body.append(page);gate.hidden=true;gate.style.display='none';input.value='';initPage();document.querySelector('.hero h1').tabIndex=-1;document.querySelector('.hero h1').focus({preventScroll:true});});
document.querySelector('#leave').addEventListener('click',()=>location.replace('about:blank'));
window.addEventListener('pageshow',event=>{if(event.persisted)location.reload();});
function initPage(){
 document.querySelector('#lock').addEventListener('click',()=>location.reload());
 const dialog=document.querySelector('#contact-dialog');document.querySelector('#contact').addEventListener('click',()=>dialog.showModal());document.querySelector('#close-contact').addEventListener('click',()=>dialog.close());dialog.addEventListener('click',event=>{if(event.target===dialog)dialog.close();});
 document.querySelector('#copy-email').addEventListener('click',async()=>{try{await navigator.clipboard.writeText('drchenjunpeng@hotmail.com');document.querySelector('#copy-status').textContent='邮箱已复制';}catch{document.querySelector('#copy-status').textContent='请选中上方邮箱手动复制。';}});
 const endpoint='https://dorr-hearts-counter.snowfox-8392.chatgpt.site/api/hearts';const count=document.querySelector('#heart-count'),button=document.querySelector('#love');let inFlight=0;
 const update=data=>{const n=Number(data.count);if(Number.isSafeInteger(n)&&n>=0)count.textContent='全网累计 '+n.toLocaleString('zh-CN')+' 次';};
 fetch(endpoint,{cache:'no-store'}).then(r=>{if(!r.ok)throw Error();return r.json();}).then(update).catch(()=>count.textContent='全网次数暂不可用');
 button.addEventListener('click',async()=>{button.classList.remove('pulse');requestAnimationFrame(()=>button.classList.add('pulse'));inFlight++;try{const r=await fetch(endpoint,{method:'POST',headers:{'Content-Type':'application/json'},body:'{}'});if(!r.ok)throw Error();update(await r.json());}catch{count.textContent='网络繁忙，请重试';}finally{inFlight--;}});
}
