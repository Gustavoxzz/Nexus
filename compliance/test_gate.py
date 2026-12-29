import json, unittest, tempfile, shutil
from pathlib import Path
from gate import check

class GateTests(unittest.TestCase):
    def setUp(self):
        folder=tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.path=Path(folder.name)
        for file in ('payload.json','nuget.json'):
            shutil.copyfile(Path('docs/compliance')/file,self.path/file)

    def test_internal(self):
        self.assertEqual(check(self.path,False),[])

    def test_distribution_closed(self):
        self.assertTrue(check(self.path,True))

    def test_new_or_missing_files(self):
        file=self.path/'payload.json'
        data=json.loads(file.read_text())
        data['driver.sys']='bad'
        file.write_text(json.dumps(data))
        self.assertTrue(check(self.path,False))
        del data['driver.sys'],data['Nexus.exe']
        file.write_text(json.dumps(data))
        self.assertTrue(check(self.path,False))

    def test_unknown_packages(self):
        (self.path/'nuget.json').write_text('{}')
        self.assertTrue(check(self.path,False))

if __name__=='__main__': unittest.main()
