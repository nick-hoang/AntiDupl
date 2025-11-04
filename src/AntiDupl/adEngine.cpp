/*
* AntiDupl.NET Program (http://ermig1979.github.io/AntiDupl).
*
* Copyright (c) 2002-2018 Yermalayeu Ihar.
*
* Permission is hereby granted, free of charge, to any person obtaining a copy 
* of this software and associated documentation files (the "Software"), to deal
* in the Software without restriction, including without limitation the rights
* to use, copy, modify, merge, publish, distribute, sublicense, and/or sell 
* copies of the Software, and to permit persons to whom the Software is 
* furnished to do so, subject to the following conditions:
*
* The above copyright notice and this permission notice shall be included in 
* all copies or substantial portions of the Software.
*
* THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR 
* IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, 
* FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE 
* AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER 
* LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
* OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
* SOFTWARE.
*/
#include "adInit.h"
#include "adStatus.h"
#include "adImageInfo.h"
#include "adOptions.h"
#include "adResult.h"
#include "adResultStorage.h"
#include "adImageDataStorage.h"
#include "adMistakeStorage.h"
#include "adThreadManagement.h"
#include "adSearcher.h"
#include "adRecycleBin.h"
#include "adEngine.h"
#include "adPerformance.h"
#include "adLogger.h"
#include "adFileUtils.h"
#include "adImageComparer.h"
#include "adDataCollector.h"
#include "AntiDupl.h"

namespace ad
{
    TEngine::TEngine(const TString & userPath)
        : _userPath(userPath)
    {
#ifdef AD_LOGGER_ENABLE
        TLogger::s_logger.SetFileOut((UserPath() + TEXT("\\debug_log.txt")).c_str(), true);
#endif//AD_LOGGER_ENABLE
        m_pInit = new TInit();
        m_pOptions = new TOptions(userPath);
        m_pStatus = new TStatus();
        m_pMistakeStorage = new TMistakeStorage(this);
        m_pImageDataStorage = new TImageDataStorage(this);
        m_pRecycleBin = new TRecycleBin(this);        
        m_pResult = new TResultStorage(this);
        m_pImageDataPtrs = new TImageDataPtrs();
        m_pCriticalSection = new TCriticalSection();
        m_pCompareManager = new TCompareManager(this);
        m_pCollectManager = new TCollectManager(this, m_pCompareManager);
        m_pSearcher = new TSearcher(this, m_pImageDataPtrs);
    }

    TEngine::~TEngine()
    {
        delete m_pMistakeStorage;
        delete m_pImageDataStorage;
        delete m_pResult;
        delete m_pImageDataPtrs;
        delete m_pCriticalSection;
        delete m_pInit;
        delete m_pCompareManager;
        delete m_pCollectManager;
        delete m_pSearcher;
        delete m_pRecycleBin;
        delete m_pStatus;
        delete m_pOptions;
#ifdef AD_LOGGER_ENABLE
#ifdef AD_PERFORMANCE_TEST
        TLogger::s_logger.SetThreadIdAnnotation(false);
        AD_LOG(TPerformanceMeasurerStorage::s_storage.Statistic());
#endif//AD_PERFORMANCE_TEST
        TLogger::s_logger.ResetOut();
#endif//AD_LOGGER_ENABLE
    }

    void TEngine::Search()
    {
        AD_FUNCTION_PERFORMANCE_TEST
        m_pStatus->ClearStatistic();
        m_pStatus->SetProgress(0, 0);
        m_pResult->Clear();

        m_pSearcher->SearchImages();

        if(m_pOptions->compare.checkOnEquality == TRUE)
        {
            m_pCompareManager->Start(m_pImageDataPtrs->size());
            m_pCompareManager->SetPriority(THREAD_PRIORITY_LOWEST);
        }
        m_pCollectManager->Start();
        m_pCollectManager->SetPriority(THREAD_PRIORITY_BELOW_NORMAL);

        size_t current = 0, total = m_pImageDataPtrs->size(); 
        for(TImageDataPtrs::iterator it = m_pImageDataPtrs->begin(); 
            it != m_pImageDataPtrs->end() && !m_pStatus->Stopped(); ++it, ++current)
        {
            TImageDataPtr pImageData = *it;
            m_pCollectManager->Add(pImageData);
            m_pStatus->SetProgress(current, total);
        }
        m_pCollectManager->Finish();

        if(m_pOptions->compare.checkOnEquality == TRUE)
        {
            m_pStatus->SetProgress(current, total);
            m_pStatus->Wait(AD_THREAD_TYPE_MAIN, 0);
            m_pCompareManager->SetPriority(THREAD_PRIORITY_NORMAL);
            m_pCompareManager->Finish();
        }

        m_pImageDataPtrs->clear();
        m_pStatus->Reset();
    }

    TResultStorage* TEngine::SearchSimilar(const adImageInfoW* pSourceImageInfo)
    {
        TResultStorage* pResult = new TResultStorage(this);
        if(pSourceImageInfo == NULL)
            return pResult;

        // Convert adImageInfoW to TImageInfo
        TImageInfo sourceImageInfo(pSourceImageInfo->path);
        sourceImageInfo.size = pSourceImageInfo->size;
        sourceImageInfo.time = pSourceImageInfo->time;
        sourceImageInfo.hash = pSourceImageInfo->hash;
        sourceImageInfo.type = pSourceImageInfo->type;
        sourceImageInfo.width = pSourceImageInfo->width;
        sourceImageInfo.height = pSourceImageInfo->height;

        // Search for images in configured search paths to populate storage
        // This ensures we have images to compare against
        // If no search paths are configured, search the source image's directory
        TImageDataPtrs searchResults;
        TSearcher searcher(this, &searchResults);
        
        if(m_pOptions->searchPaths.Size() == 0)
        {
            // No search paths configured, use source image's directory
            TString sourcePath = sourceImageInfo.path.Original();
            TString sourceDirectory = GetFileDirectory(sourcePath.c_str());
            
            // Set search path to source directory using Import with adPathWSFPtr format
            adPathWSF tempPathArray[1];
            size_t sourceDirLen = sourceDirectory.length();
            if(sourceDirLen < MAX_PATH_EX)
            {
                for(size_t i = 0; i < sourceDirLen && i < MAX_PATH_EX; i++)
                    tempPathArray[0][i] = sourceDirectory[i];
                tempPathArray[0][sourceDirLen] = L'\0';
                tempPathArray[0][MAX_PATH_EX] = TRUE; // enable subfolder
                m_pOptions->searchPaths.Import((adPathWSFPtr)tempPathArray, 1);
                
                // Search for images
                searcher.SearchImages();
                
                // Clear the temporary path
                m_pOptions->searchPaths.Import((adPathWSFPtr)NULL, 0);
            }
        }
        else
        {
            // Use existing configured search paths
            searcher.SearchImages();
        }

        // Get or create TImageData for source image
        TImageDataPtr pSourceImageData = m_pImageDataStorage->Get(sourceImageInfo);
        if(pSourceImageData == NULL)
            return pResult;

        // Load the source image file into memory if needed
        if(pSourceImageData->hGlobal == NULL)
        {
            pSourceImageData->hGlobal = LoadFileToMemory(pSourceImageData->path.Original().c_str());
            if(pSourceImageData->hGlobal == NULL)
                return pResult;
        }

        // Ensure pixel data is filled
        if(pSourceImageData->PixelDataFillingNeed(m_pOptions))
        {
            TDataCollector dataCollector(this);
            dataCollector.Fill(pSourceImageData);
        }

        if(pSourceImageData->data == NULL || !pSourceImageData->data->filled)
            return pResult;

        // Create ImageComparer
        TImageComparer* pImageComparer = CreateImageComparer(this);
        if(pImageComparer == NULL)
            return pResult;

        // Get all images from storage
        TImageDataPtrs* pImageDataPtrs = m_pImageDataStorage->GetImageData();
        if(pImageDataPtrs == NULL)
        {
            delete pImageComparer;
            return pResult;
        }

        // Temporarily disable ratio control for similarity search
        adBool originalRatioControl = m_pOptions->compare.ratioControl;
        m_pOptions->compare.ratioControl = FALSE;

        // Compare source image with all other images
        TDataCollector dataCollector(this);
        for(TImageDataPtrs::iterator it = pImageDataPtrs->begin(); it != pImageDataPtrs->end(); ++it)
        {
            TImageDataPtr pOtherImageData = *it;
            // Skip the same image
            if(TPath::EqualByPath(pSourceImageData->path, pOtherImageData->path))
                continue;

            // Ensure other image has pixel data filled
            if(pOtherImageData->PixelDataFillingNeed(m_pOptions))
            {
                // Load file into memory if needed
                if(pOtherImageData->hGlobal == NULL)
                {
                    pOtherImageData->hGlobal = LoadFileToMemory(pOtherImageData->path.Original().c_str());
                    if(pOtherImageData->hGlobal == NULL)
                        continue;
                }
                dataCollector.Fill(pOtherImageData);
            }

            // Skip if pixel data is not filled
            if(pOtherImageData->data == NULL || !pOtherImageData->data->filled)
                continue;

            double difference;
            if(pImageComparer->IsSimilar(pSourceImageData, pOtherImageData, &difference))
            {
                pResult->AddDuplImagePair(pSourceImageData, pOtherImageData, difference, AD_TRANSFORM_TURN_0);
            }
        }

        // Restore original ratio control setting
        m_pOptions->compare.ratioControl = originalRatioControl;

        delete pImageComparer;
        delete pImageDataPtrs;

        return pResult;
    }
}
