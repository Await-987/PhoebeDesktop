// Draw the eight in-betweens on each side of the spin in Phoebe's 880 x 1090
// art coordinates. The original front, profile, and back sprites stay untouched.
// Run with the same Node + sharp setup as Pack.cjs.
const fs=require('node:fs'), path=require('node:path'), sharp=require('sharp');
const root=path.resolve(__dirname,'..');
const read=name=>fs.readFileSync(path.join(root,'Artwork',name+'.svg'),'utf8');
const base=read('Phoebe'), hats=read('Headwear');
const tomato=read('TomatoClip').replace(/^[^>]*>/,'').replace('</svg>','');
const defs=base.slice(0,base.indexOf('</defs>'))+hats.split('<defs>')[1].split('</defs>')[0]+'</defs>';
const use=(name,tr='')=>'<use xlink:href="#'+name+'" transform="'+tr+'"/>';
const group=(tr,content)=>'<g transform="'+tr+'">'+content+'</g>';
const mix=(a,b,t)=>a+(b-a)*t;
function between(a,b,t){
  const values=b.match(/-?\d+\.?\d*/g);
  let i=0;
  if(a.replace(/[-.\d ]/g,'')!==b.replace(/[-.\d ]/g,'')) throw Error('Unequal path commands: '+a+' / '+b);
  const out=a.replace(/-?\d+\.?\d*/g,n=>String(+mix(+n,+values[i++],t).toFixed(2))+' ');
  if(i!==values.length) throw Error('Unequal path points');
  return out;
}
const pathInk=(d,fill='none',style='')=>'<path d="'+d+'" fill="'+fill+'" '+style+'/>';
const gold='url(#fb-gold)', line='stroke="#c39b3e" stroke-width="13"';
const pose=[
 // 9-degree steps from 18 to 81 degrees. Locations in the direction of a
 // left turn. The distant eye is occluded first. The nearer one keeps its arc.
 // jaw, temple, far eye, close eye, smile x, pin L, pin R, smile size, cheek width
  [181, 585, 262, 497, 376, 569, 648, 1,   1],
  [157, 547, 219, 453, 326, 530, 687, 1,   .96],
  [133, 501, 176, 405, 278, 481, 715, .99, .89],
  [116, 453, 131, 355, 232, 432, 757, .94, .79],
  [108, 401,  83, 308, 192, 379, 811, .83, .68],
  [111, 353,  46, 266, 163, 330, 765, .63, .6],
  [118, 311,  13, 232, 149, 289, 772, .39, .55],
  [126, 284, -15, 210, 141, 261, 779, .18, .52]
];
function portrait(i,right){
  const [jaw,temple,far,near,mouth,pinL,pinR,smile,eyeWidth]=pose[i];
  const t=(i+1)/9, s=t*t*(3-2*t);
  const blend=(a,b)=>between(a,b,s);
  const mirror=right?'translate(880 0) scale(-1 1)':'';
  const neck=temple+6;
  const back=blend(
    'M188 243 C322 142 571 125 709 272 C812 384 764 507 757 633 C754 735 818 809 777 861 C754 895 718 855 627 871 Q460 924 245 880 C174 867 128 937 94 844 C61 764 135 722 122 584 C115 503 52 358 188 243Z',
    'M171 156 C294 106 471 117 549 156 C717 257 697 358 660 529 C644 710 736 764 699 863 C672 944 604 852 477 897 Q404 783 386 557 C351 623 323 627 281 642 C288 550 160 492 97 422 C49 396 86 232 171 156Z');
  // The far curtain of hair travels behind the chin. The visible cheek is a
  // round contour, independent of eye spacing and fringe width.
  let hair=pathInk(back,gold);
  const jawLine=blend(
    'M'+(jaw+7)+' 503 Q'+(jaw-14)+' 564 '+(jaw+1)+' 596 C'+(jaw+46)+' 663 '+(neck-59)+' 659 '+(neck-12)+' 607',
    'M'+(jaw+4)+' 420 Q'+(jaw+42)+' 514 '+jaw+' 546 C'+(jaw-28)+' 614 '+(jaw+40)+' 648 '+(neck+34)+' 637');
  const cheek=jawLine+' L'+(neck+23)+' 560 L'+(neck-13)+' 408 L'+(jaw+16)+' 407 Z';
  const mask='<clipPath id="cheek"><path d="'+cheek+'"/></clipPath>';
  let face=pathInk(cheek,'#ffeada','stroke="none"')+pathInk(jawLine);
  let detail='';
  for(const x of [near+9,far-11]) detail+='<ellipse fill="url(#fb-cheek)" stroke="none" cx="'+x+'" cy="'+(592+12*s)+'" rx="59" ry="28"/>';
  if(i<4){
    detail+=group('translate('+(far-16)+' 591) scale('+eyeWidth+' 1)',pathInk('M-38 -7l-11 17m35-17-10 17','none','stroke="#ed867f" stroke-width="9"'));
  }
  if(i<6) detail+=group('translate('+(near+10)+' 596) scale('+eyeWidth+' 1)',pathInk('M-10 -8l-10 17m36-17-12 17','none','stroke="#ed867f" stroke-width="9"'));
  if(i<7)detail+=use('piece-grin','translate('+mouth+' '+(597-19*s)+') scale('+smile+' '+smile+') translate(-421 -598)');
  else detail+=pathInk('M141 572l3 2','none','stroke-width="7"');
  // Original happy eyes become the smaller upward profile arc. Never scale
  // the face or transform the two eyes together.
  const arc=between('M-59 20 Q6 -56 59 20','M-33 -2 Q-1 -36 32 7',s);
  detail+=group('translate('+near+' 522)',pathInk(arc,'none','stroke-width="'+(21-4*s)+'"'));
  if(i<4)detail+=group('translate('+[far,far+5,far+11,far+3][i]+' 521) scale('+[.97,.88,.73,.58][i]+' '+[1,1,.91,.75][i]+')',pathInk('M-59 21Q-8-57 60 19','none','stroke-width="21"'));
  face+='<g clip-path="url(#cheek)">'+detail+'</g>';
  const bang=temple-(jaw+5);
  const x=f=>jaw+5+bang*f;
  const farEdge=mix(170,97,s);
  const fringe='M'+(farEdge-5)+' 360 Q'+(farEdge-25)+' 403 '+farEdge+' '+(490-68*s)+
    ' L'+(jaw-9)+' '+(477-58*s)+' L'+(jaw+6)+' '+(524-119*s)+
    ' Q'+(jaw+26)+' '+(469-42*s)+' '+x(.12)+' 408 L'+x(.15)+' 435 L'+x(.21)+' 420 L'+x(.26)+' 430 L'+
    x(.4)+' 431 L'+x(.45)+' 427 L'+x(.49)+' 411 L'+x(.52)+' 433 L'+x(.73)+' 432 L'+x(.81)+' 412 L'+x(.83)+' 426 L'+
    x(.87)+' 407 L'+x(.91)+' 433 L'+(temple-10)+' 436 L'+(temple+3)+' '+(524+48*s)+
    ' L'+(temple-9+27*s)+' '+(571-14*s)+' L'+(temple+15)+' '+(558+4*s)+' L'+(temple+6)+' 635 Q'+
    (temple+83)+' 589 '+(temple+106)+' '+(429+128*s);
  const shadow='stroke="#c39937" stroke-width="13"';
  face+=pathInk(fringe,gold,shadow);
  face+=pathInk('M'+x(.07)+' 420 Q'+x(.04)+' 365 '+x(.11)+' 321 M'+(temple-1)+' 495 Q'+(temple+22)+' 399 '+(temple-15)+' 304','none',line);
  if(right&&i>=5)hair+=pathInk('M670 740Q695 814 648 841 M570 866Q506 864 492 744','none','stroke="#e6bd6d" stroke-width="11"');
  if(i<5)face+=pathInk('M'+x(.27)+' 418 Q'+x(.29)+' 364 '+x(.36)+' 320 M'+x(.73)+' 424 Q'+x(.75)+' 345 '+x(.68)+' 310','none',line);
  if(i===3)face+=pathInk('M126 435 Q134 426 149 430','none','stroke-width="16"');
  if(i<3) face+=group('translate('+[far,far+6,far+14,far+17][i]+' 0) scale('+[.92,.75,.48,.23][i]+' 1)',pathInk('M-86 464Q-43 395 42 429','none','stroke-width="22"'));
  face+=group('translate('+near+' 0)',pathInk(between('M-42 425 Q42 398 88 454','M-32 431 Q7 397 69 460',s),'none','stroke-width="22"'));
  // The small brown lock is on one physical side of her head only.
  const tuft=right ? group('translate('+(s*380)+' '+(s*8+39*(1-s))+')',pathInk(blend('M175 247 Q105 190 93 303 Q83 337 72 370 Q137 337 173 269 L157 301Z','M147 244 Q96 236 95 311 Q112 364 66 417 Q174 389 189 282 L177 262Z'),'#ffecb5')+
    pathInk(blend('M171 254 Q118 280 143 319 Q164 294 182 271 Z','M152 268 Q107 300 133 344 Q181 305 180 267 Z'),'#542f37','stroke-width="11"')) :
    (i<3?group('translate('+(i*4)+' 0) translate(145 264) scale('+(1-i*.23)+') translate(-145 -264)',pathInk('M175 247Q105 190 93 303L72 370Q137 337 173 269L157 301Z',gold)+pathInk('M171 254Q118 280 143 319L182 271Z','#542f37','stroke-width="11"')):'');
  const pin=[right?pinR:pinL,Math.round(291+14*s),right?[1,1,2,3,4,0,0,0][i]:1];
  // Occlude the pin at the silhouette, preserving its aspect ratio.
  const edge='<clipPath id="edge"><path d="'+back+'" transform="'+mirror+'"/></clipPath>';
  function pinned(art){
    if(!pin[2])return '';
    const clip=pin[2]===1?art:'<g clip-path="url(#edge)">'+art+'</g>';
    if(pin[2]===1)return clip;
    // Continue the stroke over the part of the pin that goes around the head.
    const bounds='<clipPath id="patch"><rect x="'+(pin[0]-84)+'" y="'+(pin[1]-82)+'" width="168" height="164"/></clipPath>';
    return bounds+clip+'<g clip-path="url(#patch)">'+group(mirror,pathInk(back))+'</g>';
  }
  const blue=pinned(use('fb-pin','translate('+pin[0]+' '+pin[1]+') rotate(-27)'));
  const pinArt=art=>edge+pinned(group('translate('+pin[0]+' '+pin[1]+') scale(1.05263)',art));
  // Store an isolated copy of the chin in the lower gutter of this cell.
  // Only this curved contour should overlap the coat in three-quarter views.
  const strip='<clipPath id="strip"><rect y="590" width="880" height="68"/></clipPath>';
  const chin=group('translate(0 344)','<g clip-path="url(#strip)">'+group(mirror,face)+'</g>');
  const ink=mask+edge+strip+group(mirror,hair+face)+tuft+blue+chin;
  return {ink,pin,pinArt};
}
function hatArt(i,right,kind){
  const t=(i+1)/9;
  const m=(a,b)=>between(a,b,t);
  const mirror=right?'translate(880 0) scale(-1 1)':'';
  if(kind===0){
    const crown=m('M205 151 Q240 51 350 27 Q530 -3 670 124 L683 173Z','M225 117 Q275 46 368 50 Q641 53 658 270 L658 270Z');
    const band=m('M216 131 L254 79 Q275 89 305 65 Q322 92 364 59 Q389 81 440 47 Q452 76 501 51 Q517 75 556 60 Q583 88 623 78 L661 126Z',
      'M228 115 L268 75 Q297 95 325 81 Q338 112 374 102 Q397 142 435 125 Q451 154 490 150 Q510 184 546 171 Q564 203 600 198 L647 221Z');
    const brim=m('M186 132 C388 54 718 83 831 203 C895 278 832 369 735 320 C625 190 412 106 188 243 Q151 275 125 305 C20 323 -14 258 71 195 Q116 155 186 132Z',
      'M225 117 C358 153 626 228 742 298 C850 425 644 386 533 342 C489 330 439 319 417 307 Q291 248 169 178 C132 152 49 99 105 85 Q132 78 225 117Z');
    return group(mirror,pathInk(crown,'#fffefc')+pathInk(band,'#3647ac','stroke-width="15"')+pathInk(brim,'#fff'));
  }
  const style=kind===1?'sailor':'mitre';
  const paths=id=>hats.split('<g id="'+id+'">')[1].split('</g>')[0].match(/<path [^>]*\/>/g);
  const a=paths(style),b=paths(style+'-side');
  function part(n,k=n){
    const d=v=>v.match(/ d="([^"]*)"/)[1];
    return a[n].replace(d(a[n]),m(d(a[n]),d(b[k])));
  }
  let ink='';
  if(kind===1){
    if(i>3)ink+=use('ties','translate('+(750-140*t)+' 203) rotate(-26) scale('+(t*.86)+')');
    ink+=pathInk(m('M123 222 C5 137 173 -17 415 -5 C641 -20 892 92 757 225 L695 253 L165 237Z',
      'M157 168 C43 70 215 -21 419 22 C586 47 769 181 631 255 L552 269 L165 170Z'),'#fffefa');
    ink+=pathInk(m('M120 176 C325 67 550 70 756 178 L772 295 Q439 290 95 279Z','M165 101 C292 82 558 178 674 217 L604 318 Q335 257 148 160Z'),'url(#blue)')+part(3,2);
    const visor=m('M50 246 Q400 21 815 241 C864 277 814 344 744 321 Q413 237 121 308 C66 325 11 278 50 246Z',
      'M38 171 Q79 118 170 143 C245 150 347 193 371 221 Q265 220 151 218 C39 213 24 193 38 171Z');
    ink+=pathInk(visor,'#283262')+part(5,4);
    for(const x of [mix(144,50,t),mix(728,366,t)])ink+='<circle cx="'+x+'" cy="'+(226-22*t)+'" r="24" fill="url(#gold)" stroke-width="10"/>';
    ink+=use('badge','translate('+(433-247*t)+' '+(62+14*t)+') rotate('+(8*t)+') scale('+(1-.31*t)+' .98)');
  }else{
    ink+=pathInk(m('M117 270 L166 82 Q254 -3 436 -58 Q615 -9 708 82 L753 200 L758 287Z','M129 149 L185 8 Q274 -49 385 -37 Q556 11 668 165 L666 235 L664 306Z'),'url(#gold)');
    ink+=pathInk(m('M159 238 L198 103 Q309 17 436 -21 Q576 23 677 106 L715 251Z','M166 145 L213 32 Q302 -6 362 -3 Q515 26 633 177 L632 269Z'),'#fffbef','stroke-width="10"');
    ink+=pathInk(m('M313 175 L319 42 Q377 3 436 -21 Q496 3 550 41 L560 178Z','M147 137 L191 26 Q218 15 239 11 Q265 6 283 4 L256 183Z'),'url(#violet)','stroke-width="11"');
    ink+=use('cross','translate('+(436-217*t)+' '+(64+6*t)+') rotate('+(15*t)+') scale('+(1-.37*t)+' '+(1-.2*t)+')');
    ink+=part(3)+part(4);
    if(i<4)ink+=use('star','translate(119 '+(241-104*t)+') scale('+(1-t)+')');
    ink+=use('star','translate('+(728-259*t)+' '+(233-26*t)+') rotate('+(14*t)+') scale(1.17)');
  }
  return group(mirror,ink);
}
async function draw(ink,w,h,box){
  const start=defs.replace('viewBox="0 0 880 1090"','viewBox="'+box+'"')
    .replace('width="880" height="1090"','width="'+w+'" height="'+h+'"');
  return sharp(Buffer.from(start+ink+'</svg>')).png().toBuffer();
}
const save=(name,width,height,parts)=>sharp({create:{width,height,channels:4,background:'#00000000'}})
  .composite(parts).png().toFile(path.join(root,'Assets','Resources',name+'.png'));
// First column contains the full-size icons. Other columns follow the same
// hair contour as the three partially hidden tomato poses, with a mip gutter.
async function marketPins(){
  const art=read('MarketPins').split('<defs>')[1].split('</defs>')[0];
  const sprites=[],styles=['pin-bow','pin-daisy','pin-moon'];
  const angles=pose.map((_,i)=>portrait(i,true)).filter(view=>view.pin[2]>=2);
  for(const [row,id] of styles.entries()){
    const icon='<defs>'+art+'</defs>'+use(id);
    const top=192*row;
    sprites.push({input:await draw(icon,160,160,'-80 -80 160 160'),left:16,top:top+16});
    for(const {pin,pinArt} of angles){
      const box=[pin[0]-96,pin[1]-96,192,192].join(' ');
      sprites.push({input:await draw(pinArt(icon),192,192,box),left:192*(pin[2]-1),top});
    }
  }
  await save('MarketPins',768,576,sprites);
}
async function main(){
  await marketPins();
  if(process.argv.includes('--pins-only'))return;
  const heads=[],caps=[],pins=[];
  const dir=path.join(root,'Assets','Resources');
  for(let k=0;k<16;k++){
    const i=k%8,right=k>=8;
    const {ink,pin,pinArt}=portrait(i,right);
    // The three partially hidden tomatoes fit in the unused corner after hat 48.
    if(pin[2]>=2){
      const box=[pin[0]-96,pin[1]-96,192,192].join(' ');
      caps.push({input:await draw(pinArt(tomato),128,128,box),left:1200+128*(pin[2]-2),top:1836});
    }
    pins.push(pin.join(','));
    heads.push({input:await draw(ink,512,512,'-72 -12 1024 1024'),left:k%4*512,top:Math.floor(k/4)*512});
    for(let style=0;style<3;style++){
      const n=style*16+k;
      const hat=hatArt(i,right,style);
      caps.push({input:await draw(hat,400,204,'-60 -85 1000 510'),left:n%5*400,top:Math.floor(n/5)*204});
    }
  }
  await save('TurnHeads',2048,2048,heads);
  await save('TurnHats',2000,2040,caps);
  fs.writeFileSync(path.join(dir,'TurnPins.csv'),pins.join('\n')+'\n');
}
main().catch(e=>{console.error(e);process.exitCode=1});
