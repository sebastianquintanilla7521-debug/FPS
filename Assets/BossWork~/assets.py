from pathlib import Path as P
import re, uuid
D=P('Animations/RoofGiant')
def guid(p):return re.search(r'guid: (\w+)',P(str(p)+'.meta').read_text())[1]
def meta(p,template=None):
 f=P(str(p)+'.meta')
 uid=guid(p) if f.exists() else uuid.uuid4().hex
 t=P(str(template)+'.meta').read_text() if template else 'fileFormatVersion: 2\nguid: 0\n'
 f.write_text(re.sub(r'(?m)^guid: \w+', 'guid: '+uid,t),encoding='utf-8')
 return uid
