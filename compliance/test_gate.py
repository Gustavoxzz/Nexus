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

    def test_replaced_dependency(self):
        file=self.path/'payload.json'
        data=json.loads(file.read_text())
        data['LibreHardwareMonitorLib.dll']='0'*64
        file.write_text(json.dumps(data))
        self.assertIn('Unexpected dependency digest: LibreHardwareMonitorLib.dll', check(self.path,False))

    def test_tampered_notice(self):
        from unittest.mock import patch
        original=Path.read_bytes
        def tamper(path):
            return b'changed' if path.name=='ResetExplode-MIT.txt' else original(path)
        with patch.object(Path,'read_bytes',tamper):
            self.assertIn('Notice mismatch: docs/licenses/ResetExplode-MIT.txt',check(self.path,False))

    def test_installed_manifest(self):
        import package_bom
        from unittest.mock import patch
        (self.path/'licenses').mkdir()
        for name in ('payload.json','nuget.json'):
            (self.path/name).unlink()
        exe=self.path/'Nexus.exe'
        exe.write_bytes(b'fixture')
        (self.path/'Nexus.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{
            'includedFrameworks':[{'name':'Microsoft.NETCore.App','version':'10.0.16'}]}}))
        with patch.dict('os.environ',{'GITHUB_SHA':'fixture'}):
            package_bom.create(self.path)
        package_bom.verify(self.path)
        extra=self.path/'extra.dll'
        extra.write_bytes(b'extra')
        with self.assertRaisesRegex(ValueError,'file set'):
            package_bom.verify(self.path)
        extra.unlink()
        exe.write_bytes(b'changed')
        with self.assertRaisesRegex(ValueError,'digest'):
            package_bom.verify(self.path)

    def test_unknown_packages(self):
        (self.path/'nuget.json').write_text('{}')
        self.assertTrue(check(self.path,False))

if __name__=='__main__': unittest.main()
