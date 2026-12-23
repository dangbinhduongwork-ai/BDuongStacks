// Run with Node to exercise the offline page without hardware. DOM events are synthetic.
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';
import assert from 'node:assert/strict';
const page = readFileSync(new URL('../docs/touch-check.html',import.meta.url),'utf8');
const events = {}, controls = {}, context = {
    innerWidth: 960, innerHeight: 480, requestAnimationFrame(){return 1},
    addEventListener(name,f){events[name]=f},
    document: { querySelector(name){return controls[name] ??= {
        getContext(){return {}},classList:{toggle(){}},
        addEventListener(name,f){events[name]=f}
    }},addEventListener(name,f){events[name]=f}}
};
runInNewContext(page.match(/<script>([\s\S]+)<\/script>/)[1],context);
const send=(type,pointerId,pointerType='touch')=>events[type]({type,pointerId,pointerType,clientX:100,clientY:200});
const active=()=>controls['#active'].textContent;
send('pointerdown',2,'mouse');
assert.equal(active(),'0 điểm');
for(const id of [3,1,7,9])send('pointerdown',id);
for(let i=0;i<8000;i++) send('pointermove',3);
assert.equal(runInNewContext('points.get(3).trail.length',context),24);
assert.equal(active(),'4 điểm');
for(const id of [7,3,9,1]){send('pointerup',id);send('lostpointercapture',id)}
assert.match(controls['#status'].textContent,/nhả đủ/);
send('pointerdown',7);send('pointercancel',7);send('pointerup',7);
assert.doesNotMatch(controls['#status'].textContent,/nhả đủ/);
send('pointerdown',12);events.blur();assert.equal(active(),'0 điểm');
send('pointerdown',13);events.resize();
assert.match(controls['#counts'].textContent,/Hủy 3/);
controls['#reset'].onclick();
assert.match(controls['#counts'].textContent,/Đỉnh 0.*Nhấn 0.*Hủy 0/);
console.log('PASS · offline touch page, four simultaneous touch IDs, bounded trace, cancel, blur and resize');
