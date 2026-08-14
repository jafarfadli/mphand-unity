using TMPro;
using UnityEngine;

public class HandConsumerExample : MonoBehaviour
{
    public TextMeshProUGUI displayOutput;
    void Update()
    {
        var hi = HandInput.Instance;
        if (hi == null) return;

        string displayText = "";

        if (hi.IsRightPresent)
        {
            bool[] r = hi.GetRightHand();
            for (int i = 0; i < 5; i++)
            {
                string upCondition = r[i]? "1":"0";
                displayText += upCondition;
            }
        }

        displayText += " ";

        if (hi.IsLeftPresent){
            bool[] l = hi.GetLeftHand();
            for (int j = 0; j < 5; j++)
            {
                string upCondition = l[j]? "1":"0";
                displayText += upCondition;                
            }
        }

        displayOutput.text = displayText;
    }
}