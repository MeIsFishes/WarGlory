"""Render existing OBJ geometry as structure-only references, without changing game art."""
from pathlib import Path
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d.art3d import Poly3DCollection
import numpy as np

ROOT = Path(__file__).resolve().parents[4]
SOURCES = [f'karl-level{level}-structure.obj' for level in range(1, 6)]
out = Path(__file__).parent / 'WeaponReferences'
out.mkdir(exist_ok=True)
colors = {'steel':'#b8c3ca', 'cloth':'#ece3cd', 'wrap':'#d8c6a4', 'leather':'#70452f'}
for level, filename in enumerate(SOURCES, 1):
    path=ROOT/'ArtSources/Animations/Weapons/Karl'/filename
    vertices=[]
    faces=[]
    materials=[]
    material='steel'
    for line in path.read_text(encoding='utf-8').splitlines():
        fields=line.split()
        if not fields: continue
        if fields[0]=='v': vertices.append([float(x) for x in fields[1:4]])
        elif fields[0]=='usemtl': material=fields[1]
        elif fields[0]=='f':
            faces.append([int(x.split('/')[0])-1 for x in fields[1:]])
            materials.append(material)
    vertices=np.array(vertices)
    low, high=vertices.min(0), vertices.max(0)
    center=(low+high)/2
    extent=high-low
    fig=plt.figure(figsize=(10,10),facecolor='#303841')
    for i,azimuth in enumerate((-90,-65),1):
        ax=fig.add_subplot(1,2,i,projection='3d',computed_zorder=False)
        # Display original XY profile upright; depth is original Z, without altering mesh.
        polygons=[[(vertices[k,0],vertices[k,2],vertices[k,1]) for k in f] for f in faces]
        poly=Poly3DCollection(polygons,facecolors=[colors.get(m,'#b8c3ca') for m in materials],edgecolor='#20252c',linewidth=.2)
        ax.add_collection3d(poly)
        ax.set_xlim(low[0]-4,high[0]+4)
        ax.set_ylim(low[2]-4,high[2]+4)
        ax.set_zlim(low[1]-4,high[1]+4)
        ax.set_box_aspect((max(extent[0],1),max(extent[2],1),max(extent[1],1)))
        ax.set_proj_type('ortho')
        ax.view_init(elev=5,azim=azimuth)
        ax.set_axis_off()
        ax.set_facecolor('#303841')
        ax.set_title('Front geometry' if i==1 else 'Oblique geometry',color='white',fontsize=12)
    fig.suptitle(f'Karl sword structure source {level} - geometry only',color='white',fontsize=14)
    fig.subplots_adjust(left=0,right=1,bottom=0,top=.94,wspace=0)
    output=out/f'karl-sword-source-{level}.png'
    fig.savefig(output,dpi=150,facecolor=fig.get_facecolor())
    plt.close(fig)
    print(f'{level}: {len(vertices)} vertices; {len(faces)} faces; bounds {extent.tolist()}; {output}')
