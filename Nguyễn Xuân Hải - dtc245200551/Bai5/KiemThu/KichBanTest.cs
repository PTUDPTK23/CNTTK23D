using System.Net.Http.Json;
using System.Text.Json;
using System.Text;
using var http=new HttpClient{BaseAddress=new Uri("http://localhost:5000")};
int failed=0;
void Check(bool ok,string name){Console.WriteLine($"{(ok?"PASS":"FAIL")} {name}");if(!ok)failed++;}
Check((await http.GetAsync("/")).IsSuccessStatusCode,"GET /");
foreach(var (answer,score) in new[]{("ok",3),(new string('a',20),6),(new string('a',50),8),(new string('a',80),10)}){
 using var response=await http.PostAsJsonAsync("/api/submissions",new{assignmentId=1,studentId="SVTEST",answerText=answer});
 var result=await response.Content.ReadFromJsonAsync<JsonElement>();Check(response.IsSuccessStatusCode && result.GetProperty("score").GetInt32()==score && result.GetProperty("grader").GetString()=="Grading.GrpcService",$"score {score}");}
Check((int)(await http.PostAsJsonAsync("/api/submissions",new{assignmentId=1,studentId="SVTEST"})).StatusCode==400,"missing answerText");
Check((int)(await http.PostAsync("/api/submissions",new StringContent("{",Encoding.UTF8,"application/json"))).StatusCode==400,"invalid JSON");
Environment.ExitCode=failed==0?0:1;
