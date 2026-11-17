import json, os, re
from pathlib import Path
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, LongTable
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib import colors
from reportlab.lib.pagesizes import letter, landscape
from xml.sax.saxutils import escape

root=Path(__file__).parent
raw=json.loads((root/'assets.json').read_text())
rows=[]
for section,name,stem,typ,desc,anim,priority,uses,status in raw:
    ext='.png' if stem.startswith(('UI_','TX_','DC_')) else '.prefab' if stem.startswith('FX_') else '.fbx'
    rows.append([name,'LV_'+stem+'_01'+ext,desc,typ,anim,priority,uses,status])
assert len({r[1] for r in rows})==len(rows)
assert all(all(str(v).strip() for v in r) for r in rows)
letter_paras=[
'Hi,',
'I am working on Last Vacancy, a short first-person horror game set in a run-down 1960s roadside motel in the desert. The player arrives at sunset and finds a giant robot behind the building. Once they enter the motel, rooms lead into repeating hallways and spaces that are much larger than the building should allow. The goal is to explore, fight the service machines, shut down the motel systems and escape.',
'The art should feel realistic and stylized. I want believable wood, metal, fabric and tile, with wear that makes the motel feel old and abandoned. The shapes can be exaggerated, especially on the robots and weapons. The supplied motel, TV robot and Channel 12 shotgun images are the main visual references. Keep the TV robot\'s long arms, tape-deck body and old television head. Keep the shotgun\'s wood stock, cream casing, yellow screen and small star details.',
'Use faded cream, mustard, turquoise, dark wood and tarnished brass throughout the game. The courtyard starts with warm sunset lighting. Inside, the lighting becomes dimmer and colder, with fluorescent service halls and an oversized indoor pool. Repeated doors, familiar furniture and empty spaces should make the motel feel wrong. The horror should come from the atmosphere and mechanical creatures.',
'Gameplay is mostly exploration and short fights, with simple maintenance objectives. The player has a pistol, a shotgun and a flashlight that uses ordinary batteries. Enemies and important objects need clear shapes that are readable in dark rooms. The TV robot is the main walking enemy, the Inspector is a stationary ranged machine, and the giant Curator is the final boss. Recorded radios and tapes provide instructions instead of talking NPCs.',
'Please start with the High-priority assets so we can test the full route and combat. Reuse the existing motel and robot pieces where possible, and build the interiors from shared modules. The spreadsheet lists each distinct asset, its file name, animation needs and estimated number of placements. Repeated placements use the same asset. Finish the required gameplay pieces before spending time on decorative props or detailed hand animation.',
'Thanks,',
'Sebastian Quintanilla'
]
notes=[
('Scope','One approximately 20-minute game: courtyard, reception, Room 108, duplicated halls, laundry, indoor pool, pump room and control room, followed by the courtyard boss. This list uses the earlier Last Vacancy design proposal with the newer supplied TV robot and Channel 12 shotgun visuals. Other unspecified art details are production estimates for this assignment.'),
('Asset count and reuse',f'{len(rows)} distinct deliverables are listed. Estimated uses means placements or repeated uses, not separately modeled copies. The 7 TV Porters and 4 Inspectors reuse two enemy designs; the three boss panels reuse one design. Existing models shown in references need inspection and finishing, not automatic rebuilding. Shared texture atlases support the listed meshes; unique close-up weapon/enemy textures are included with their model deliverables.'),
('Priority','High: needed to test the playable route, fights, interactions or readable feedback. Medium: establishes the intended setting or completes supporting interface features. Low: decorative or optional polish after the prototype works.'),
('File naming','LV_CATEGORY_name_01.ext. LV identifies Last Vacancy. Categories: EN enemy, BS boss, WP weapon, CH character, ENV environment, PR prop, PK pickup, TX texture, DC decal, FX effect, UI interface. Names use underscores and no spaces. Increment 01 for an actual variant, not every placement. Animation clips use the same base name plus _AN_walk, _AN_attack and similar state names.'),
('3D delivery','Deliver editable source files plus FBX meshes with clean UVs, consistent meter scale and useful pivots. Doors pivot at their hinges, guns have separate moving pieces, and modular parts snap to a 4 m grid. Provide base color, normal and mask textures, plus emission where needed. Use 2048 px textures for close-up characters and weapons, and shared atlases for ordinary props. Texture suffixes: _BaseColor, _Normal, _Mask and _Emissive.'),
('2D and effects delivery','Deliver transparent PNG artwork and layered source files for UI and decals. Use nine-slice panels where indicated. Interface text stays editable in the game and uses one readable, licensed font. Atlas/state-strip rows require all named states in that single deliverable. FX rows include a Unity prefab and any supporting particle texture or material. Texture-atlas rows include the maps stated in their description.'),
('Animation and readability','Keep locomotion clips in place and separate from attacks and deaths. Weapon and machine movement may use rigid-part animation. Provide visible attack windups and clear shutdown poses. Do not rely on color alone for warnings. Avoid rapid flashing, overly bright muzzle flashes or UI that blocks the center of the view.'),
('Boundaries','The rotary phone is a static prop in this version. No third gun or extra enemy species is added. Audio recordings and sound effects are handled separately from this art list. Menu layouts reuse the shared buttons, panels, sliders and checkbox graphics. Source references: Last_Vacancy_Game_Design.pdf (proposed v1.0) and the user-supplied motel, weapon, mood-board and TV robot images.')
]
payload={'rows':rows,'letter':letter_paras,'notes':notes}
(root/'content.json').write_text(json.dumps(payload),encoding='utf-8')
styles=getSampleStyleSheet()
styles.add(ParagraphStyle(name='BodyCustom',fontName='Helvetica',fontSize=10,leading=14,spaceAfter=10,textColor=colors.HexColor('#292724')))
styles.add(ParagraphStyle(name='SmallCustom',fontName='Helvetica',fontSize=8.5,leading=11))
styles.add(ParagraphStyle(name='FileCustom',fontName='Helvetica',fontSize=7.5,leading=10,wordWrap='CJK'))
styles.add(ParagraphStyle(name='HeadCustom',fontName='Helvetica-Bold',fontSize=19,leading=23,spaceAfter=12,textColor=colors.HexColor('#60482D')))
styles.add(ParagraphStyle(name='TH',fontName='Helvetica-Bold',fontSize=8,leading=10,textColor=colors.white))
def p(t,style='SmallCustom'): return Paragraph(escape(str(t)),styles[style])
def footer(c,d):
    c.setStrokeColor(colors.HexColor('#C5B99C')); c.line(28,29,764,29)
    c.setFont('Helvetica',8); c.setFillColor(colors.HexColor('#62594D'))
    c.drawString(28,17,'LAST VACANCY  /  JUST ADD CONTENT  /  SEBASTIAN QUINTANILLA'); c.drawRightString(764,17,str(d.page))
story=[p('Last Vacancy','HeadCustom'),p('Artist cover letter','BodyCustom')]
for x in letter_paras: story.append(p(x,'BodyCustom'))
story.append(PageBreak());story.append(p('Art direction and delivery notes','HeadCustom'))
for title,body in notes: story.append(Paragraph('<b>'+escape(title)+'.</b> '+escape(body),styles['BodyCustom']))
story.append(PageBreak());story.append(p('Art asset spreadsheet','HeadCustom'))
story.append(p('96 distinct assets. Estimated uses are planning quantities; reusable pieces are delivered once.','BodyCustom'))
headers=['Name','Filename','Description','Asset type','Animations / states','Priority','Est. uses','Work / reuse notes']
data=[[p(x,'TH') for x in headers]]
for r in rows: data.append([p(v,'FileCustom' if j==1 else 'SmallCustom') for j,v in enumerate(r)])
t=LongTable(data,colWidths=[85,107,205,61,105,43,34,96],repeatRows=1,hAlign='LEFT')
t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#514532')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),6),('RIGHTPADDING',(0,0),(-1,-1),6),('TOPPADDING',(0,0),(-1,-1),7),('BOTTOMPADDING',(0,0),(-1,-1),7),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white,colors.HexColor('#F3F0E8')]),('LINEBELOW',(0,0),(-1,0),1,colors.HexColor('#B6A47F'))]))
story.append(t)
doc=SimpleDocTemplate(str(root/'Just_Add_Content_Last_Vacancy.pdf'),pagesize=landscape(letter),leftMargin=28,rightMargin=28,topMargin=30,bottomMargin=40,title='Just Add Content - Last Vacancy',author='Sebastian Quintanilla')
doc.build(story,onFirstPage=footer,onLaterPages=footer)
print('Created PDF and data:',len(rows),'assets')
