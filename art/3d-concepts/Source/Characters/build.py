"""Run from this directory. Only bake freshly built models."""
import sys,subprocess
names=['Torven','Varr','Moss','Solvi','Eldra']
for hero in sys.argv[1:] or names:
 assert hero in names
 subprocess.run([sys.executable,"eldra-original/model.py"] if hero=="Eldra" else [sys.executable,"heroes.py",hero],check=True)
 subprocess.run(['blender','-b','--factory-startup','-t','3','--python-exit-code','1','--python','bake.py','--',hero],check=True)
