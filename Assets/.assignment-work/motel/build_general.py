from pathlib import Path
from xml.sax.saxutils import escape
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.pagesizes import letter
from reportlab.lib import colors
from pypdf import PdfReader
root=Path(__file__).parent
s=getSampleStyleSheet()
s.add(ParagraphStyle(name='TitleG',fontName='Helvetica-Bold',fontSize=17,leading=21,spaceAfter=9))
s.add(ParagraphStyle(name='BodyG',fontName='Helvetica',fontSize=10,leading=13,spaceAfter=8))
s.add(ParagraphStyle(name='CellG',fontName='Helvetica',fontSize=9,leading=11))
s.add(ParagraphStyle(name='HeadG',fontName='Helvetica-Bold',fontSize=9,leading=11,textColor=colors.white))
def p(t,st='BodyG'):return Paragraph(escape(t),s[st])
def table(rows):
 data=[[p(x,'HeadG') for x in ['Asset','Description','Type','Animations','Priority']]]+[[p(x,'CellG') for x in row] for row in rows]
 t=Table(data,colWidths=[83,210,64,115,60],repeatRows=1)
 t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#494949')),('VALIGN',(0,0),(-1,-1),'TOP'),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white,colors.HexColor('#F1F1F1')]),('TOPPADDING',(0,0),(-1,-1),5),('BOTTOMPADDING',(0,0),(-1,-1),5),('LEFTPADDING',(0,0),(-1,-1),5),('RIGHTPADDING',(0,0),(-1,-1),5)]))
 return t
rooms=[
['Lobby','Small motel lobby with faded cream walls and a tiled floor.','3D room','None','High'],
['Guest room','Simple bedroom with old wallpaper and worn carpet.','3D room','None','High'],
['Hallway','Long repeating hallway with dim ceiling lights.','3D room','None','High'],
['Pool room','Large tiled room with an empty swimming pool.','3D room','None','Medium'],
['Columns','Square concrete columns used for support and cover.','3D prop','None','High'],
['Doors','Worn wooden motel doors with brass handles.','3D prop','Open, close','High'],
['Bed','Simple wooden bed with a faded patterned blanket.','3D prop','None','Medium'],
['Front desk','Long wooden reception counter with a cream top.','3D prop','None','Medium'],
['Chair','Small wooden chair with worn turquoise upholstery.','3D prop','None','Low'],
['Table lamp','Old brass lamp with a yellowed fabric shade.','3D prop','None','Low']]
other=[
['Player robot','Small cream maintenance robot with a blaster arm.','3D unit','Idle, move, shoot','High'],
['TV enemy','Tall robot with a television head and long metal arms.','3D enemy','Idle, walk, attack, hit, death','High'],
['Phone enemy','Small rotary-phone creature that walks on cords.','3D enemy','Idle, crawl, attack, hit, death','High'],
['Projector enemy','Stationary projector robot with a large glowing lens.','3D enemy','Scan, shoot, hit, death','High'],
['Surface textures','Shared worn wood, cream paint, metal and tile textures.','2D atlas','None','Medium'],
['Projectiles','Simple glowing bolts; blue for the player and orange for enemies.','VFX','Travel, impact','High'],
['Hit effect','Small sparks showing where an enemy takes damage.','VFX','Quick burst','High'],
['Death effect','Brief smoke and sparks as the defeated enemy fades away.','VFX','Burst, fade','High'],
['Health bar','Small bar above an enemy that appears when it is hit.','UI','Decrease, fade','High'],
['Gold icon','Gold coin used for rewards and the on-screen Gold counter.','UI','Fly to counter','High'],
['XP icon','Blue diamond marked XP, used for rewards and the XP counter.','UI','Fly to counter','High'],
['Reward sparkle','Small bright sparkle to emphasize an earned reward.','VFX','Brief flash','Medium'],
['HUD panel','Plain dark panel holding the Gold and XP counters.','UI','None','High'],
['Route arrow','Simple arrow repeated along the route drawn by the player.','UI','Appear along route','High'],
['Menu panel','Simple cream panel for start, pause and end screens.','UI','None','Medium'],
['Menu button','Plain turquoise button reused for different menu choices.','UI','Highlight, press','Medium']]
story=[p('Just Add Content: Motel Machines','TitleG'),p('Sebastian Quintanilla'),p('Artist cover letter','TitleG')]
for t in ['Hi,','Motel Machines uses the sample game design with a creepy 1960s motel setting. Players guide a robot through the motel and fight machines made from old electronics. Enemies take damage and briefly show health bars. When defeated, they fade away and give Gold and XP rewards.','The art should be realistic but slightly stylized. Use faded cream, turquoise, old wood and rusty metal. Rooms should feel empty and repetitive. Keep enemies easy to tell apart, and make attacks and rewards clear. We can reuse the same props throughout the motel. Please start with the High-priority assets.','Thanks, Sebastian Quintanilla']:story.append(p(t))
story.append(Spacer(1,5));story.append(p('Rooms and props','TitleG'))
story.append(p('One design of each item, reused as needed. High = needed for the prototype; Medium = supporting art; Low = decoration.'))
story.append(table(rooms));story.append(PageBreak());story.append(p('Characters, effects and interface','TitleG'))
story.append(p('One design per row. Projectiles use two color versions. Enemy death animations last under one second.'))
story.append(table(other))
def foot(c,d):
 c.setFont('Helvetica',8);c.setFillColor(colors.grey);c.drawString(40,20,'JUST ADD CONTENT');c.drawRightString(572,20,str(d.page))
out=root/'Just_Add_Content_Two_Pages.pdf'
SimpleDocTemplate(str(out),pagesize=letter,leftMargin=40,rightMargin=40,topMargin=32,bottomMargin=36,title='Just Add Content - Motel Machines',author='Sebastian Quintanilla').build(story,onFirstPage=foot,onLaterPages=foot)
r=PdfReader(out);print('Pages:',len(r.pages));assert len(r.pages)==2
assert all(float(pg.mediabox.height)>float(pg.mediabox.width) for pg in r.pages)
