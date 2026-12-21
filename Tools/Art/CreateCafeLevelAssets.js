/* Rebuild the editable Rainy Cafe scene and prefabs after generating textures and audio. */
const fs=require('fs'), crypto=require('crypto');
const read=p=>fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').replace(/\r\n/g,'\n');
const write=(p,s)=>fs.writeFileSync(p,s);
const guid=p=>crypto.createHash('sha256').update('cozymaze-cafe-v1/'+p).digest('hex').slice(0,32);
const old=p=>read(p+'.meta').match(/guid: ([a-f0-9]{32})/)[1];
const meta=(p,body)=>write(p+'.meta','fileFormatVersion: 2\nguid: '+guid(p)+'\n'+body);
const defaultMeta='DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
for(const dir of ['Assets/Materials/Cafe','Assets/Prefabs/Cafe']) {
  fs.mkdirSync(dir,{recursive:true}); meta(dir,'folderAsset: yes\n'+defaultMeta);
}
for(const name of ['CafeWall.cs','CafeInterior.cs','CafeWindow.shader']) {
  const p='Assets/Scripts/'+name, src=name.endsWith('.cs')?'Assets/Scripts/LibraryWall.cs':'Assets/Materials/Library/LibraryMote.shader';
  write(p+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
for(const name of ['CafePlaster','CafeOak','CafeTiles']) {
  const p='Assets/Materials/Cafe/'+name+'.png';
  write(p+'.meta',read('Assets/Materials/Library/Walnut.png.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
const map=new Map();
const specs=[
  ['LibraryWallWood','CafePlaster','CafePlaster','3','0.018'],
  ['LibraryParquet','CafeTiles','CafeTiles','4','0.014'],
  ['LibraryTotemWood','CafeOak','CafeOak','1.8','0.022'],
  ['LibraryPanel','CafePanel','CafeOak','2','0.018'],
  ['LibraryLettering','CafeLettering'],['LibraryBrass','CafeBrass'],
  ['LibraryEnamel','CafeEnamel'],['LibraryAccent','CafeAccent'],['LibrarySky','CafeSky'],['AmberLamp','CafeLamp']
];
for(const [source,name,texture,size,relief] of specs) {
  const src='Assets/Materials/Library/'+source+'.mat', dst='Assets/Materials/Cafe/'+name+'.mat';
  map.set(old(src),guid(dst));
  let s=read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name);
  if(texture) s=s.replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid('Assets/Materials/Cafe/'+texture+'.png'))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: '+size).replace(/_Relief: [\d.]+/,'_Relief: '+relief);
  if(name==='CafeTiles') s=s.replace(/_Smoothness: .*/,'_Smoothness: 0.42');
  if(name==='CafeEnamel'||name==='CafeAccent') s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.13, g: 0.30, b: 0.27, a: 1}');
  if(name==='CafeLettering') s=s.replace(/_OutlineColor: .*/,'_OutlineColor: {r: 0.09, g: 0.04, b: 0.02, a: 0.95}');
  if(name==='CafeSky') s=s.replace(/_ZenithColor: .*/,'_ZenithColor: {r: 0.11, g: 0.20, b: 0.27, a: 1}')
    .replace(/_HorizonColor: .*/,'_HorizonColor: {r: 0.40, g: 0.51, b: 0.50, a: 1}')
    .replace(/_CloudColor: .*/,'_CloudColor: {r: 0.52, g: 0.59, b: 0.58, a: 1}');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
function standard(name,color) {
  const src='Assets/Materials/Forest/ForestEnamel.mat', dst='Assets/Materials/Cafe/'+name+'.mat';
  write(dst,read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name)
    .replace(/_Color: \{r: [^}]+\}/,'_Color: {r: '+color[0]+', g: '+color[1]+', b: '+color[2]+', a: 1}')
    .replace(/_Metallic: .*/,'_Metallic: 0.04').replace(/_Glossiness: .*/,'_Glossiness: 0.18'));
  write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
standard('Chalkboard',[.07,.15,.13]); standard('Chalk',[.80,.72,.53]);
{
  const src='Assets/Materials/Library/AmberLamp.mat', dst='Assets/Materials/Cafe/RainWindow.mat';
  let s=read(src).split('  m_SavedProperties:')[0].replace(/^  m_Name:.*$/m,'  m_Name: Rain Window')
    .replace(/m_Shader: .*/,'m_Shader: {fileID: 4800000, guid: '+guid('Assets/Scripts/CafeWindow.shader')+', type: 3}');
  s+='  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs: []\n    m_Ints: []\n    m_Floats:\n    - _Warmth: 0.55\n    m_Colors: []\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n';
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
const mat=name=>'{fileID: 2100000, guid: '+guid('Assets/Materials/Cafe/'+name+'.mat')+', type: 2}';
const prefabs=['Wall','Floor','Sign','MazeWinnerScreen'];
for(const name of prefabs) map.set(old('Assets/Prefabs/Library/'+name+'.prefab'),guid('Assets/Prefabs/Cafe/'+name+'.prefab'));
function remap(s){for(const [a,b] of map) s=s.split(a).join(b); return s;}
for(const name of prefabs) {
  const src='Assets/Prefabs/Library/'+name+'.prefab', dst='Assets/Prefabs/Cafe/'+name+'.prefab';
  let s=remap(read(src));
  if(name==='Wall') {
    s=s.replace(old('Assets/Scripts/LibraryWall.cs'),guid('Assets/Scripts/CafeWall.cs'))
      .replace(/  shelves:[\s\S]*$/,'  wood: '+mat('CafeOak')+'\n  brass: '+mat('CafeBrass')+'\n  glass: '+mat('RainWindow')+'\n  board: '+mat('Chalkboard')+'\n  chalk: '+mat('Chalk')+'\n');
  }
  if(name==='MazeWinnerScreen') s=s.replace('  libraryMotif: 1','  libraryMotif: 0\n  cafeMotif: 1')
    .replace(/gold: \{r: 1, g: 0.70, b: 0.30, a: 1\}/g,'gold: {r: 1, g: 0.73, b: 0.39, a: 1}');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
let scene=remap(read('Assets/Scenes/Enchanted Library.unity'))
  .replace('m_Name: Library Soundscape','m_Name: Cafe Soundscape')
  .replace('m_Name: Library Interior','m_Name: Cafe Interior')
  .replace(old('Assets/Audio/EnchantedLibraryAmbient.wav'),guid('Assets/Audio/RainyCafeAmbient.wav'))
  .replace(old('Assets/Scripts/LibraryInterior.cs'),guid('Assets/Scripts/CafeInterior.cs'))
  .replace(/  moteShader: .*\n/,'')
  .replace(/  ceiling: .*\n/,'  ceiling: '+mat('CafeOak')+'\n')
  .replace(/m_FogColor: .*/,'m_FogColor: {r: 0.34, g: 0.31, b: 0.26, a: 1}')
  .replace(/m_AmbientSkyColor: .*/,'m_AmbientSkyColor: {r: 0.57, g: 0.43, b: 0.30, a: 1}')
  .replace(/m_AmbientEquatorColor: .*/,'m_AmbientEquatorColor: {r: 0.39, g: 0.29, b: 0.19, a: 1}');
const scenePath='Assets/Scenes/Rainy Cafe.unity';
write(scenePath,scene); meta(scenePath,defaultMeta);
write('Assets/Audio/RainyCafeAmbient.wav.meta',read('Assets/Audio/EnchantedLibraryAmbient.wav.meta')
  .replace(/guid: [a-f0-9]{32}/,'guid: '+guid('Assets/Audio/RainyCafeAmbient.wav')));
console.log('Created Rainy Cafe assets.');
