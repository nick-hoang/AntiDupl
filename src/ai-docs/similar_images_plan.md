# Plan: Implement "Find Similar Images" Feature

This document outlines the plan to implement a "find similar images" feature, focusing on the WinForms frontend and handling images with different aspect ratios.

### Phase 1: Core C++ Engine Modifications

1.  **Update Image Comparison Logic (`adImageComparer.cpp`)**
    *   Introduce an image transformation step. Before two images are compared, they should both be resized to a fixed square dimension (e.g., 64x64 pixels). This normalization step will allow the existing comparison algorithm to work on images that originally had different aspect ratios.
    *   This can be done by creating a temporary, resized `adPixelData` object for each image before passing them to the core comparison function.

2.  **Implement New Search Function in `adSearcher`**
    *   In `adSearcher.h`, declare a new public function, for example: `TResultPtrs SearchSimilar(const adImageInfo* pSourceImageInfo)`.
    *   In `adSearcher.cpp`, implement this function. It will:
        *   Take the `adImageInfo` of the source image as input.
        *   Iterate through all other images currently loaded in the `adImageDataStorage`.
        *   For each image, use the updated `adImageComparer` logic (with resizing) to compare it against the source image.
        *   Collect all images that meet the similarity criteria (i.e., have a difference below the configured threshold) into a new list of `adResult` objects.
        *   Return the list of results.

3.  **Expose New Function via DLL Export (`AntiDupl.cpp`)**
    *   Create a new C-style exported function that can be called from .NET. This function will act as a wrapper around the new `adSearcher::SearchSimilar` method.
    *   The function signature might look like: `adError adSearchSimilar(adHandle handle, const adImageInfo* pSourceImageInfo, adResult** ppResult, adSize* pResultSize)`.

### Phase 2: .NET Core Wrapper Updates

1.  **Update `CoreLib.cs`**
    *   Add a new P/Invoke method signature for the `adSearchSimilar` function exported from the C++ DLL.
    *   Create a new public C# method, `SearchSimilar(CoreImageInfo sourceImageInfo)`, which will:
        *   Call the P/Invoke method.
        *   Marshal the `CoreImageInfo` object to the native `adImageInfo` struct.
        *   Receive the array of results from the native code and marshal them back into a `List<CoreResult>`.
        *   Return the list of `CoreResult` objects.

### Phase 3: WinForms Frontend Implementation

1.  **Add Context Menu to Results View**
    *   In `GUIControl/ResultsListView.cs` or its context menu class (`GUIControl/ResultsListViewContextMenu.cs`), add a new menu item named "Find Similar Images".
    *   This menu item should be enabled only when a single result row is selected.

2.  **Create a New Form for Displaying Similar Images**
    *   Create a new `Form` named `SimilarImagesForm.cs`.
    *   Design this form to display a grid of images. A `FlowLayoutPanel` is a good choice for this, as it will automatically wrap the images.
    *   Set the `AutoScroll` property of the `FlowLayoutPanel` to `true`.

3.  **Implement the Search and Display Logic**
    *   In `Form/MainForm.cs`, create an event handler for the new "Find Similar Images" context menu item.
    *   The handler will:
        *   Get the selected `CoreResult` from the `ResultsListView`. The user will need a way to specify which of the two images in the pair they want to search for (e.g., by which image panel they right-clicked on).
        *   Call the new `m_core.SearchSimilar(selectedImageInfo)` method to get the list of similar images.
        *   Create a new instance of `SimilarImagesForm`.
        *   Populate the `SimilarImagesForm` with the results. This involves iterating through the returned `List<CoreResult>` and, for each result, creating a `PictureBox` (or a custom user control with a PictureBox and a Label for the file name) and adding it to the `FlowLayoutPanel` on the `SimilarImagesForm`.
        *   Display the `SimilarImagesForm` as a dialog.
