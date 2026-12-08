using System;
using ConditionalField;
using UnityCollections;
using UnityEngine;
using UnityEngine.Rendering;

namespace KOOP
{
    /// <owner>Noé</owner>
    /// <summary>
    /// Component for quick billboarding. Gives the component the same world rotation as the camera rendering it.
    /// </summary>
    public class Billboard : MonoBehaviour
    {
        public static class TagHandles
        {
            public static readonly TagHandle MainCameraHandle;

            static TagHandles()
            {
                MainCameraHandle = TagHandle.GetExistingTag("MainCamera");
            }
        }
        
        [Tooltip("Rotation-based copies the camera rotation, Position-based compares this transform's position with the camera's")]
        [SerializeField] private BillboardAlignment _alignmentLogic = BillboardAlignment.CamRotationBased;

        [Tooltip("Toggling this will make the billboard align while staying vertical, not tilting up or down.")]
        [SerializeField] private bool _verticalBillboard = false;
        
        [Tooltip("If this is on, we will attempt to maintain our local up vector as we rotate. This can prevent the billboard from seeing to spin when the camera passes over it")]
        [SerializeField, ConditionalField(nameof(_alignmentLogic), BillboardAlignment.CamPositionBased)] private bool _useLocalUp = false;

        private bool _onlyFaceMainCamera = false;
        
        private enum BillboardAlignment
        {
            CamPositionBased = 0,
            CamRotationBased = 1
        }
        
        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += AlignBillboard;
            RefreshOnlyFaceMainCamera();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= AlignBillboard;
        }

        private void AlignBillboard(ScriptableRenderContext context, Camera camera)
        {
            // Check the tag, since that's a bit faster than comparing to Camera.main and this gets called a lot
            if (_onlyFaceMainCamera && !camera.CompareTag(TagHandles.MainCameraHandle))
            {
                return;
            }
            
            switch (_alignmentLogic)
            {
                case BillboardAlignment.CamRotationBased:
                    Quaternion rotLook = camera.transform.rotation;

                    if (_verticalBillboard)
                    {
                        rotLook = Quaternion.Euler(new Vector3(0f, rotLook.eulerAngles.y, 0f));
                    }

                    transform.rotation = rotLook;
                    break;

                case BillboardAlignment.CamPositionBased:
                    Vector3 posLook = camera.transform.position;

                    if (posLook != transform.position)
                    {
                        if (_verticalBillboard)
                        {
                            posLook.y = transform.position.y;
                        }

                        Vector3 upVector = Vector3.up;

                        if (_useLocalUp)
                        {
                            var deltaPosition = posLook - transform.position;
                            var deltaRotation = Quaternion.FromToRotation(transform.forward, deltaPosition);
                            upVector = deltaRotation * transform.up;
                        }

                        transform.LookAt(posLook, upVector);
                    }

                    break;
            }
        }

        private void RefreshOnlyFaceMainCamera()
        {
            _onlyFaceMainCamera = false;
            
            using PooledList<Canvas> canvases = new();
            GetComponentsInChildren(includeInactive: true, canvases.BackingList);

            foreach (var canvas in canvases)
            {
                if (canvas.renderMode == RenderMode.WorldSpace)
                {
                    // World space camera can only render in one rotation per frame
                    // Bias towards facing the main camera as the best available behavior
                    _onlyFaceMainCamera = true;
                    return;
                }
            }
        }
    }
}