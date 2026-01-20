function Createblock() {
    var tmplevel = 0;
    var BlockName = document.getElementById("BlockPrefix").value;
    var BlockPrefix = document.getElementById("BlockPrefix").value;
    var NoofLevel = document.getElementById("NoofLevel").value;
    var TotalUnitPerLevel = document.getElementById("TotalUnitPerLevel").value;
    document.getElementById("outputrow").innerHTML = '';
    console.log("Block Name           : " + BlockName);
    console.log("Block Prefix         : " + BlockPrefix);
    console.log("No of Level          : " + NoofLevel);
    console.log("Total Unit Per Level : " + TotalUnitPerLevel);

    //Level Create
    for (let index = 1; index <= NoofLevel; index++) {
        console.log("Level : " + index);
        document.getElementById("outputrow").innerHTML += ' <div class="col-12"><h5>    Level - ' + index + ' </h5> </div>';
        tmplevel = index;
        //Unit Create
        for (let index = 1; index <= TotalUnitPerLevel; index++) {
            console.log("Unit : " + BlockPrefix + " - " + tmplevel + " - " + index);
            if (index <= 9) {
                document.getElementById("outputrow").innerHTML += ' <div class="col-2" id="' + tmplevel + index + '" ><h5>' + BlockPrefix + " - " + tmplevel + " - " + 0 + index + ' </h5>  <input name="BlockPrefix" type="text" value="' + BlockPrefix + '" />  <input name="tmplevel" type="text" value="' + tmplevel + '" />  <input name="index" type="text" value="' + 0 + index + '" />  <button type="button" onclick="Deleteunit(' + tmplevel.toString() + index.toString() + ')" class="btn btn-default">X</button> </div>';

            }
            else {

                document.getElementById("outputrow").innerHTML += ' <div class="col-2" id="' + tmplevel + index + '" ><h5>' + BlockPrefix + " - " + tmplevel + " - " + index + ' </h5>  <input name="BlockPrefix" type="text" value="' + BlockPrefix + '" />  <input name="tmplevel" type="text" value="' + tmplevel + '" />  <input name="index" type="text" value="' + index + '" />  <button type="button" onclick="Deleteunit(' + tmplevel.toString() + index.toString() + ')" class="btn btn-default">X</button> </div>';
            }

        }
    }

}
function Deleteunit(did) {
    console.log("Delete Id : " + did);
    document.getElementById(did).style.display = "none";
}