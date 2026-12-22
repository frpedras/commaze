/* Rebuild the editable Pyramid Interior scene and prefabs after generating textures and audio. */
const fs=require('fs'), crypto=require('crypto');
const read=p=>fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').replace(/\r\n/g,'\n');
const write=(p,s)=>fs.writeFileSync(p,s);
const guid=p=>crypto.createHash('sha256').update('cozymaze-pyramid-v1/'+p).digest('hex').slice(0,32);
const old=p=>read(p+'.meta').match(/guid: ([a-f0-9]{32})/)[1];
const meta=(p,body)=>write(p+'.meta','fileFormatVersion: 2\nguid: '+guid(p)+'\n'+body);
const defaultMeta='DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';
for(const dir of ['Assets/Materials/Pyramid','Assets/Prefabs/Pyramid']) {
  fs.mkdirSync(dir,{recursive:true}); meta(dir,'folderAsset: yes\n'+defaultMeta);
}
for(const name of ['PyramidWall.cs','PyramidInterior.cs','PyramidSunbeam.shader']) {
  const p='Assets/Scripts/'+name, src=name.endsWith('.cs')?'Assets/Scripts/LibraryWall.cs':'Assets/Materials/Library/LibraryMote.shader';
  write(p+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
for(const name of ['PyramidLimestone','PyramidPaving']) {
  const p='Assets/Materials/Pyramid/'+name+'.png';
  write(p+'.meta',read('Assets/Materials/Library/Walnut.png.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(p)));
}
const map=new Map();
const specs=[
  ['CafePlaster','PyramidLimestone','PyramidLimestone','4','0.045'],
  ['CafeTiles','PyramidPaving','PyramidPaving','4','0.028'],
  ['CafeOak','PyramidTrim','PyramidLimestone','4','0.025'],
  ['CafePanel','PyramidPanel','PyramidLimestone','4','0.025'],
  ['CafeLettering','PyramidLettering'],['CafeBrass','PyramidGold'],
  ['CafeEnamel','PyramidTurquoise'],['CafeAccent','PyramidCut'],['CafeSky','PyramidSky'],['CafeLamp','PyramidAperture']
];
for(const [source,name,texture,size,relief] of specs) {
  const src='Assets/Materials/Cafe/'+source+'.mat', dst='Assets/Materials/Pyramid/'+name+'.mat';
  map.set(old(src),guid(dst));
  let s=read(src).replace(/^  m_Name:.*$/m,'  m_Name: '+name);
  if(texture) s=s.replace(/(m_Texture: \{fileID: 2800000, guid: )[a-f0-9]{32}/,'$1'+guid('Assets/Materials/Pyramid/'+texture+'.png'))
    .replace(/_WorldSize: [\d.]+/,'_WorldSize: '+size).replace(/_Relief: [\d.]+/,'_Relief: '+relief);
  if(name==='PyramidTrim'||name==='PyramidPanel') s=s.replace(/_Tint: \{r: [^}]+\}/,'_Tint: {r: 0.83, g: 0.75, b: 0.62, a: 1}');
  if(name==='PyramidPaving') s=s.replace(/_Smoothness: .*/,'_Smoothness: 0.22');
  if(name==='PyramidTurquoise') s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.13, g: 0.40, b: 0.37, a: 1}');
  if(name==='PyramidCut') s=s.replace(/_Color: \{r: [^}]+\}/,'_Color: {r: 0.30, g: 0.17, b: 0.075, a: 1}');
  if(name==='PyramidLettering') s=s.replace(/_OutlineColor: .*/,'_OutlineColor: {r: 0.13, g: 0.07, b: 0.025, a: 0.95}');
  if(name==='PyramidAperture') s=s.replace(/_Glow: .*/,'_Glow: {r: 1, g: 0.78, b: 0.42, a: 1}');
  if(name==='PyramidSky') s=s.replace(/_ZenithColor: .*/,'_ZenithColor: {r: 0.22, g: 0.15, b: 0.08, a: 1}')
    .replace(/_HorizonColor: .*/,'_HorizonColor: {r: 0.69, g: 0.44, b: 0.22, a: 1}');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
{
  const src='Assets/Materials/Pyramid/PyramidAperture.mat', dst='Assets/Materials/Pyramid/Sunbeam.mat';
  let s=read(src).split('  m_SavedProperties:')[0].replace(/^  m_Name:.*$/m,'  m_Name: Sunbeam')
    .replace(/m_Shader: .*/,'m_Shader: {fileID: 4800000, guid: '+guid('Assets/Scripts/PyramidSunbeam.shader')+', type: 3}');
  s+='  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs: []\n    m_Ints: []\n    m_Floats:\n    - _Opacity: 0.075\n    m_Colors:\n    - _Tint: {r: 1, g: 0.72, b: 0.39, a: 1}\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n';
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
const egyptMats={
  TotemBrass:'PyramidGold',TotemCarvedLettering:'PyramidLettering',TotemCarvedPanel:'PyramidPanel',
  TotemEnamel:'PyramidTurquoise',TotemSandstone:'PyramidTrim',Material_Sign:'PyramidTrim',
  Material_Wall:'PyramidLimestone',Floor:'PyramidPaving'
};
for(const [source,name] of Object.entries(egyptMats)) {
  const p='Assets/Materials/'+source+'.mat';
  if(fs.existsSync(p)) map.set(old(p),guid('Assets/Materials/Pyramid/'+name+'.mat'));
}
const mat=name=>'{fileID: 2100000, guid: '+guid('Assets/Materials/Pyramid/'+name+'.mat')+', type: 2}';
const prefabs=['Wall','Floor','Sign','MazeWinnerScreen'];
for(const name of prefabs) map.set(old('Assets/Prefabs/Cafe/'+name+'.prefab'),guid('Assets/Prefabs/Pyramid/'+name+'.prefab'));
function remap(s){for(const [a,b] of map) s=s.split(a).join(b); return s;}
for(const name of prefabs) {
  const source=(name==='Sign'||name==='MazeWinnerScreen')?'Egypt':'Cafe';
  const src='Assets/Prefabs/'+source+'/'+name+'.prefab', dst='Assets/Prefabs/Pyramid/'+name+'.prefab';
  let s=remap(read(src));
  if(name==='Wall') s=s.replace(old('Assets/Scripts/CafeWall.cs'),guid('Assets/Scripts/PyramidWall.cs'))
    .replace(/  wood:[\s\S]*$/,'  trim: '+mat('PyramidTrim')+'\n  cut: '+mat('PyramidCut')+'\n  turquoise: '+mat('PyramidTurquoise')+'\n  gold: '+mat('PyramidGold')+'\n');
  write(dst,s); write(dst+'.meta',read(src+'.meta').replace(/guid: [a-f0-9]{32}/,'guid: '+guid(dst)));
}
let scene=remap(read('Assets/Scenes/Rainy Cafe.unity'))
  .replace('m_Name: Cafe Soundscape','m_Name: Pyramid Soundscape')
  .replace('m_Name: Cafe Interior','m_Name: Pyramid Interior')
  .replace(old('Assets/Audio/RainyCafeAmbient.wav'),guid('Assets/Audio/PyramidInteriorAmbient.wav'))
  .replace(old('Assets/Scripts/CafeInterior.cs'),guid('Assets/Scripts/PyramidInterior.cs'))
  .replace(/  ceiling: .*\n  brass: .*\n  lamp: .*\n/,'  stone: '+mat('PyramidLimestone')+'\n  gold: '+mat('PyramidGold')+'\n  aperture: '+mat('PyramidAperture')+'\n  sunbeam: '+mat('Sunbeam')+'\n  dustShader: {fileID: 4800000, guid: '+old('Assets/Materials/Library/LibraryMote.shader')+', type: 3}\n')
  .replace(/m_FogColor: .*/,'m_FogColor: {r: 0.45, g: 0.29, b: 0.15, a: 1}')
  .replace(/m_AmbientSkyColor: .*/,'m_AmbientSkyColor: {r: 0.58, g: 0.39, b: 0.21, a: 1}')
  .replace(/m_AmbientEquatorColor: .*/,'m_AmbientEquatorColor: {r: 0.40, g: 0.26, b: 0.14, a: 1}')
  .replace(/m_AmbientGroundColor: .*/,'m_AmbientGroundColor: {r: 0.21, g: 0.13, b: 0.07, a: 1}');
const scenePath='Assets/Scenes/Pyramid Interior.unity';
write(scenePath,scene); meta(scenePath,defaultMeta);
write('Assets/Audio/PyramidInteriorAmbient.wav.meta',read('Assets/Audio/RainyCafeAmbient.wav.meta')
  .replace(/guid: [a-f0-9]{32}/,'guid: '+guid('Assets/Audio/PyramidInteriorAmbient.wav')));
console.log('Created Pyramid Interior assets.');
