"""Encode the shader's original four-channel paper data and Unity material references.
No inputs except our own mathematical pigment functions and shader.
"""
from pathlib import Path
import zlib,struct,hashlib,subprocess
destination=Path('unity')
destination.mkdir(exist_ok=True)
script=subprocess.check_output(['./node_modules/.bin/esbuild','--bundle','--platform=node','--minify','--loader=js'],input=b"import {paperTexture} from './wash.js';process.stdout.write(paperTexture().image.data)")
data=subprocess.check_output(['node'],input=script)
assert len(data)==256*256*4
def pack(n):return struct.pack('>I',n)
def chunk(kind,b):return pack(len(b))+kind+b+pack(zlib.crc32(kind+b)&0xffffffff)
out=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',pack(256)*2+bytes([8,6,0,0,0]))
rows=b''.join(b'\0'+data[j*1024:(j+1)*1024] for j in reversed(range(256)))
out+=chunk(b'IDAT',zlib.compress(rows,9))+chunk(b'IEND',b'')
(destination/'PaperPigment.png').write_bytes(out)
def guid(name):return hashlib.sha256(('RogueHalla.Originals.20261216.'+name).encode()).hexdigest()[:32]
def meta(name,s):
    (destination/(name+'.meta')).write_text('fileFormatVersion: 2\nguid: '+guid(name)+'\n'+s+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
tex='{fileID: 2800000, guid: '+guid('PaperPigment.png')+', type: 3}'
shader='{fileID: 4800000, guid: '+guid('RogueHallaWash.shader')+', type: 3}'
meta('PaperPigment.png','''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 0
    linearTexture: 0
  isReadable: 0
  maxTextureSize: 256
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteMode: 0
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 256
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
''')
meta('RogueHallaWash.shader','''ShaderImporter:
  externalObjects: {}
  defaultTextures:
  - _Paper: '''+tex+'''
  nonModifiableTextures: []
  preprocessorOverride: 0
''')
for name,scale in [('EnvironmentWash',1),('CofferWash',8.77193)]:
    body='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: NAME
  m_Shader: LINK_SHADER
  m_Parent: {fileID: 0}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 1
  m_CustomRenderQueue: -1
  stringTagMap: {}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _Paper:
        m_Texture: LINK_PAPER
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}
    m_Ints: []
    m_Floats:
    - _Pigment: 1
    - _GrainScale: GRAIN
    - _FlipTags: 1
    - _Motion: 1
    m_Colors: []
  m_BuildTextureStacks: []
'''.replace('NAME',name).replace('LINK_SHADER',shader).replace('LINK_PAPER',tex).replace('GRAIN',str(scale))
    (destination/(name+'.mat')).write_text(body)
    meta(name+'.mat','''NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 2100000
''')
print('Unity wash materials and deterministic 256² paper field written.')

